using System.Globalization;
using StarWarsDatapad.Application.Swapi;
using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.Application.Characters;

/// <summary>
/// Character queries over the cached SWAPI collections. swapi.info has no search, so filtering happens here.
/// This is also the anti-corruption boundary: SWAPI records go in, our domain models come out.
/// </summary>
public sealed class CharacterService(ISwapiClient swapi) : ICharacterService
{
    // "padme" finds "Padmé", "SKY" finds "Skywalker".
    private const CompareOptions NameMatchOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private static readonly CompareInfo Comparer = CultureInfo.InvariantCulture.CompareInfo;

    private const string HumanSpeciesName = "Human";

    private static readonly StringComparer NameOrder = StringComparer.InvariantCultureIgnoreCase;

    public async Task<IReadOnlyList<CharacterSummary>> SearchAsync(string? query, CancellationToken cancellationToken)
    {
        // A SwapiUnavailableException is left to propagate: the API layer maps it to 502.
        var people = await swapi.GetPeopleAsync(cancellationToken);
        var term = query?.Trim();

        return people
            .Where(person => string.IsNullOrEmpty(term) || NameContains(person.Name, term))
            .Select(ToSummary)
            .OfType<CharacterSummary>()
            .OrderBy(character => character.Name, NameOrder)
            .ToList();
    }

    public async Task<CharacterDetails?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return null;
        }

        // Without the person there is nothing to show, so a SwapiUnavailableException here propagates (502).
        var people = await swapi.GetPeopleAsync(cancellationToken);
        var person = people.FirstOrDefault(p => IdOf(p.Url) == id);

        if (person is null)
        {
            return null;
        }

        // Joins are by numeric id (SwapiUrl), never by URL string, so a trailing slash on either side doesn't matter.
        var hasExplicitSpecies = person.Species.Count > 0;
        var speciesId = IdOf(person.Species.FirstOrDefault());
        var homeworldId = IdOf(person.Homeworld);
        var filmIds = IdsOf(person.Films);
        var starshipIds = IdsOf(person.Starships);
        var vehicleIds = IdsOf(person.Vehicles);

        // Each related collection loads on its own: one failing marks only its section unavailable.
        // Sections with nothing to resolve are not fetched, so they can't be reported unavailable.
        // Sequential on purpose: the collections are cached, and the order of UnavailableSections stays fixed.
        var loader = new SectionLoader(cancellationToken);

        // SWAPI leaves species empty for humans, so an empty list is still fetched, to assume Human.
        // An explicit species URL that doesn't parse has nothing to resolve: it is not "no species".
        var species = hasExplicitSpecies && speciesId is null
            ? null
            : await loader.LoadAsync(
                CharacterSections.Species,
                swapi.GetSpeciesAsync,
                all => ResolveSpecies(all, speciesId),
                whenUnavailable: null);

        var homeworld = homeworldId is { } pid
            ? await loader.LoadAsync(
                CharacterSections.Homeworld,
                swapi.GetPlanetsAsync,
                all => FindById(all, p => p.Url, pid) is { } p ? ToPlanetInfo(p) : null,
                whenUnavailable: null)
            : null;

        // Every film is returned (the view dims the ones the character isn't in), so films are always fetched.
        var films = await loader.LoadAsync(
            CharacterSections.Films,
            swapi.GetFilmsAsync,
            all => all
                .Select(f => ToFilmAppearance(f, appearsIn: IsIn(f.Url, filmIds)))
                .OrderBy(f => f.EpisodeId)
                .ToList(),
            whenUnavailable: []);

        var starships = starshipIds.Count > 0
            ? await loader.LoadAsync(
                CharacterSections.Starships,
                swapi.GetStarshipsAsync,
                all => all
                    .Where(s => IsIn(s.Url, starshipIds))
                    .Select(ToCraftInfo)
                    .OrderBy(c => c.Name, NameOrder)
                    .ToList(),
                whenUnavailable: [])
            : [];

        var vehicles = vehicleIds.Count > 0
            ? await loader.LoadAsync(
                CharacterSections.Vehicles,
                swapi.GetVehiclesAsync,
                all => all
                    .Where(v => IsIn(v.Url, vehicleIds))
                    .Select(ToCraftInfo)
                    .OrderBy(c => c.Name, NameOrder)
                    .ToList(),
                whenUnavailable: [])
            : [];

        return new CharacterDetails(
            id,
            person.Name,
            ToAttributes(person),
            species,
            homeworld,
            films,
            starships,
            vehicles,
            loader.UnavailableSections);
    }

    private static bool NameContains(string name, string term) =>
        Comparer.IndexOf(name, term, NameMatchOptions) >= 0;

    // People without a parseable id can't be linked to a detail view, so they are skipped rather than failing the list.
    private static CharacterSummary? ToSummary(SwapiPerson person) =>
        IdOf(person.Url) is { } id ? new CharacterSummary(id, person.Name) : null;

    private static int? IdOf(string? url) => SwapiUrl.TryGetId(url, out var id) ? id : null;

    // Unparseable URLs are dropped here, which is what makes dangling references disappear from the result.
    private static HashSet<int> IdsOf(IEnumerable<string> urls) =>
        urls.Select(IdOf).OfType<int>().ToHashSet();

    private static bool IsIn(string url, HashSet<int> ids) => IdOf(url) is { } id && ids.Contains(id);

    private static T? FindById<T>(IEnumerable<T> resources, Func<T, string> url, int id)
        where T : class =>
        resources.FirstOrDefault(r => IdOf(url(r)) == id);

    private static CharacterAttributes ToAttributes(SwapiPerson p) => new(
        BirthYear: SwapiValue.Normalize(p.BirthYear),
        Gender: SwapiValue.Normalize(p.Gender),
        Height: SwapiValue.Normalize(p.Height),
        Mass: SwapiValue.Normalize(p.Mass),
        EyeColor: SwapiValue.Normalize(p.EyeColor),
        HairColor: SwapiValue.Normalize(p.HairColor),
        SkinColor: SwapiValue.Normalize(p.SkinColor));

    /// <summary>The species with <paramref name="speciesId"/>, or, when there is none, Human marked as assumed.</summary>
    private static SpeciesInfo? ResolveSpecies(IReadOnlyList<SwapiSpecies> all, int? speciesId)
    {
        if (speciesId is { } id)
        {
            return FindById(all, s => s.Url, id) is { } given ? ToSpeciesInfo(given, isAssumed: false) : null;
        }

        return all.FirstOrDefault(IsHuman) is { } human ? ToSpeciesInfo(human, isAssumed: true) : null;
    }

    private static bool IsHuman(SwapiSpecies s) =>
        string.Equals(s.Name, HumanSpeciesName, StringComparison.OrdinalIgnoreCase);

    private static SpeciesInfo ToSpeciesInfo(SwapiSpecies s, bool isAssumed) => new(
        s.Name,
        Classification: SwapiValue.Normalize(s.Classification),
        Designation: SwapiValue.Normalize(s.Designation),
        AverageHeight: SwapiValue.Normalize(s.AverageHeight),
        AverageLifespan: SwapiValue.Normalize(s.AverageLifespan),
        Language: SwapiValue.Normalize(s.Language),
        IsAssumed: isAssumed);

    private static PlanetInfo ToPlanetInfo(SwapiPlanet p) => new(
        p.Name,
        Population: SwapiValue.Normalize(p.Population),
        Terrain: SwapiValue.Normalize(p.Terrain),
        Climate: SwapiValue.Normalize(p.Climate),
        SurfaceWater: SwapiValue.Normalize(p.SurfaceWater),
        Diameter: SwapiValue.Normalize(p.Diameter),
        RotationPeriod: SwapiValue.Normalize(p.RotationPeriod),
        OrbitalPeriod: SwapiValue.Normalize(p.OrbitalPeriod),
        Gravity: SwapiValue.Normalize(p.Gravity));

    private static FilmAppearance ToFilmAppearance(SwapiFilm f, bool appearsIn) =>
        new(f.Title, f.EpisodeId, SwapiValue.Normalize(f.ReleaseDate), appearsIn);

    private static CraftInfo ToCraftInfo(SwapiStarship s) =>
        ToCraftInfo(s.Name, s.StarshipClass, s.Model, s.Manufacturer, s.Crew, s.Passengers);

    private static CraftInfo ToCraftInfo(SwapiVehicle v) =>
        ToCraftInfo(v.Name, v.VehicleClass, v.Model, v.Manufacturer, v.Crew, v.Passengers);

    private static CraftInfo ToCraftInfo(
        string name, string craftClass, string model, string manufacturer, string crew, string passengers) => new(
        name,
        Class: SwapiValue.Normalize(craftClass),
        Model: SwapiValue.Normalize(model),
        Manufacturer: SwapiValue.Normalize(manufacturer),
        Crew: SwapiValue.Normalize(crew),
        Passengers: SwapiValue.Normalize(passengers));

    /// <summary>Loads one related section, turning a SWAPI failure into an entry in <see cref="UnavailableSections"/>.</summary>
    private sealed class SectionLoader(CancellationToken cancellationToken)
    {
        private readonly List<string> _unavailable = [];

        public IReadOnlyList<string> UnavailableSections => _unavailable;

        public async Task<TResult> LoadAsync<TSource, TResult>(
            string section,
            Func<CancellationToken, Task<IReadOnlyList<TSource>>> fetch,
            Func<IReadOnlyList<TSource>, TResult> map,
            TResult whenUnavailable)
        {
            IReadOnlyList<TSource> all;

            try
            {
                all = await fetch(cancellationToken);
            }
            catch (SwapiUnavailableException)
            {
                // Only SWAPI failures degrade the section; cancellation and bugs still propagate.
                _unavailable.Add(section);
                return whenUnavailable;
            }

            return map(all);
        }
    }
}

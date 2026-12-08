using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using StarWarsDatapad.Application.Characters;
using StarWarsDatapad.Domain.Characters;

namespace StarWarsDatapad.Api.Controllers;

/// <summary>
/// Character search and details. Thin by design: call the service, map the result to HTTP.
/// SWAPI failures are not handled here; they surface as 502 through <c>SwapiUnavailableExceptionHandler</c>.
/// </summary>
[ApiController]
[Route("api/characters")]
public sealed class CharactersController(ICharacterService characters) : ControllerBase
{
    /// <summary>Longest accepted search term. [ApiController] answers anything longer with a 400 ValidationProblem.</summary>
    public const int MaxSearchLength = 100;

    /// <summary>Lists characters whose name contains <paramref name="search"/>, sorted by name; all when omitted.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CharacterSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<CharacterSummary>>> Search(
        [FromQuery, StringLength(MaxSearchLength)] string? search,
        CancellationToken cancellationToken)
    {
        var results = await characters.SearchAsync(search, cancellationToken);
        return Ok(results);
    }

    /// <summary>Returns one character's details. Sections SWAPI couldn't load are listed in <c>unavailableSections</c>.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CharacterDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    public async Task<ActionResult<CharacterDetails>> GetById(int id, CancellationToken cancellationToken)
    {
        var details = await characters.GetDetailsAsync(id, cancellationToken);

        return details is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Character not found",
                detail: $"No character with id {id} exists.")
            : Ok(details);
    }
}

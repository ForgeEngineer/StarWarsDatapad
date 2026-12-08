import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DatapadStore, DetailsState } from '../../core/datapad.store';
import { lukeDetails } from '../../testing/character-details.fixture';
import { CharacterDetailsComponent } from './character-details';

describe('CharacterDetailsComponent', () => {
  const store = {
    details: signal<DetailsState>({ status: 'idle' }),
    retryDetails: vi.fn(),
  };

  let fixture: ComponentFixture<CharacterDetailsComponent>;

  function el(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function section(name: 'attributes' | 'species' | 'homeworld'): HTMLElement {
    return el().querySelector<HTMLElement>(`section[aria-labelledby="${name}-title"]`)!;
  }

  /** The label/value pairs of a section's table. */
  function rows(name: 'attributes' | 'species' | 'homeworld'): [string, string][] {
    return Array.from(section(name).querySelectorAll('tr')).map((tr) => [
      tr.querySelector('th')!.textContent!.trim(),
      tr.querySelector('td')!.textContent!.trim(),
    ]);
  }

  function cardTitle(name: 'species' | 'homeworld'): string | undefined {
    return section(name).querySelector('.card-name')?.textContent?.trim();
  }

  async function render(state: DetailsState): Promise<void> {
    store.details.set(state);
    TestBed.configureTestingModule({
      imports: [CharacterDetailsComponent],
      providers: [{ provide: DatapadStore, useValue: store }],
    });
    fixture = TestBed.createComponent(CharacterDetailsComponent);
    await fixture.whenStable();
  }

  beforeEach(() => store.retryDetails.mockClear());

  it('asks for a selection when idle', async () => {
    await render({ status: 'idle' });

    expect(el().textContent?.trim()).toBe('Select a character to view details');
  });

  it('shows a loading status while loading', async () => {
    await render({ status: 'loading' });

    expect(el().querySelector('[role="status"]')?.textContent?.trim()).toBe('Loading details…');
    expect(el().querySelector('h2')).toBeNull();
  });

  it('says the character was not found', async () => {
    await render({ status: 'notFound' });

    expect(el().textContent?.trim()).toBe('Character not found.');
  });

  describe('on error', () => {
    const state: DetailsState = {
      status: 'error',
      errorMessage: 'The Star Wars API is unavailable right now. Try again shortly.',
    };

    it('shows the error message', async () => {
      await render(state);

      expect(el().querySelector('[role="alert"]')?.textContent).toContain(
        'The Star Wars API is unavailable right now. Try again shortly.',
      );
    });

    it('retries when Retry is clicked', async () => {
      await render(state);

      const retry = el().querySelector<HTMLButtonElement>('[role="alert"] button')!;
      expect(retry.textContent?.trim()).toBe('Retry');
      retry.click();

      expect(store.retryDetails).toHaveBeenCalledOnce();
    });
  });

  describe('when loaded', () => {
    it('shows the name with a decorative avatar', async () => {
      await render({ status: 'loaded', data: lukeDetails() });

      expect(el().querySelector('h2')?.textContent?.trim()).toBe('Luke Skywalker');
      expect(el().querySelector('svg.avatar')?.getAttribute('aria-hidden')).toBe('true');
    });

    it('lists the attributes with their units', async () => {
      await render({ status: 'loaded', data: lukeDetails() });

      expect(section('attributes').querySelector('h3')?.textContent?.trim()).toBe('ATTRIBUTES');
      expect(rows('attributes')).toEqual([
        ['Birth year', '19BBY'],
        ['Gender', 'male'],
        ['Height', '172 cm'],
        ['Mass', '77 kg'],
        ['Eye color', 'blue'],
        ['Hair color', 'blond'],
        ['Skin color', 'fair'],
      ]);
    });

    it('shows missing attributes as "Unknown" and groups large numbers', async () => {
      const luke = lukeDetails();
      await render({
        status: 'loaded',
        data: {
          ...luke,
          attributes: { ...luke.attributes, birthYear: null, mass: '1,358', hairColor: null },
        },
      });

      expect(rows('attributes')).toEqual(
        expect.arrayContaining([
          ['Birth year', 'Unknown'],
          ['Mass', '1,358 kg'],
          ['Hair color', 'Unknown'],
        ]),
      );
    });

    describe('species', () => {
      it('shows the species name and its details', async () => {
        await render({ status: 'loaded', data: lukeDetails() });

        expect(section('species').querySelector('h3')?.textContent?.trim()).toBe('SPECIES');
        expect(cardTitle('species')).toContain('Human');
        expect(rows('species')).toEqual([
          ['Classification', 'mammal'],
          ['Designation', 'sentient'],
          ['Average height', '180 cm'],
          ['Average lifespan', '120 yr'],
          ['Language', 'Galactic Basic'],
        ]);
      });

      it('shows a non-numeric lifespan as-is and a missing value as "Unknown"', async () => {
        const luke = lukeDetails();
        await render({
          status: 'loaded',
          data: {
            ...luke,
            species: { ...luke.species!, averageLifespan: 'indefinite', language: null },
          },
        });

        expect(rows('species')).toEqual(
          expect.arrayContaining([
            ['Average lifespan', 'indefinite'],
            ['Language', 'Unknown'],
          ]),
        );
      });

      it('badges an assumed species and explains why', async () => {
        await render({ status: 'loaded', data: lukeDetails() });

        const badge = section('species').querySelector('.badge');
        expect(badge?.textContent).toContain('assumed');
        expect(badge?.getAttribute('title')).toBe(
          'SWAPI does not list a species for this character; humans are unlisted by convention',
        );
      });

      it('does not badge a species SWAPI listed', async () => {
        const luke = lukeDetails();
        await render({
          status: 'loaded',
          data: { ...luke, species: { ...luke.species!, isAssumed: false } },
        });

        expect(section('species').querySelector('.badge')).toBeNull();
      });

      it('says the species could not be loaded when SWAPI failed', async () => {
        await render({
          status: 'loaded',
          data: lukeDetails({ species: null, unavailableSections: ['species'] }),
        });

        expect(section('species').textContent).toContain("Couldn't load species.");
        expect(section('species').querySelector('table')).toBeNull();
      });

      it('says the species is not available when there is none', async () => {
        await render({ status: 'loaded', data: lukeDetails({ species: null }) });

        expect(section('species').textContent).toContain('Not available');
        expect(section('species').textContent).not.toContain("Couldn't load");
        expect(section('species').querySelector('table')).toBeNull();
      });
    });

    describe('homeworld', () => {
      it('shows the planet name and its details', async () => {
        await render({ status: 'loaded', data: lukeDetails() });

        expect(section('homeworld').querySelector('h3')?.textContent?.trim()).toBe('HOMEWORLD');
        expect(cardTitle('homeworld')).toBe('Tatooine');
        expect(rows('homeworld')).toEqual([
          ['Population', '200,000'],
          ['Terrain', 'desert'],
          ['Climate', 'arid'],
          ['Surface water', '1%'],
          ['Diameter', '10,465 km'],
          ['Rotation period', '23 hr'],
          ['Orbital period', '304 d'],
          ['Gravity', '1 standard'],
        ]);
      });

      it('shows missing planet values as "Unknown"', async () => {
        const luke = lukeDetails();
        await render({
          status: 'loaded',
          data: { ...luke, homeworld: { ...luke.homeworld!, population: null, diameter: null } },
        });

        expect(rows('homeworld')).toEqual(
          expect.arrayContaining([
            ['Population', 'Unknown'],
            ['Diameter', 'Unknown'],
          ]),
        );
      });

      it('says the homeworld could not be loaded when SWAPI failed', async () => {
        await render({
          status: 'loaded',
          data: lukeDetails({ homeworld: null, unavailableSections: ['homeworld'] }),
        });

        expect(section('homeworld').textContent).toContain("Couldn't load homeworld.");
        expect(section('homeworld').querySelector('table')).toBeNull();
      });

      it('says the homeworld is not available when there is none', async () => {
        await render({ status: 'loaded', data: lukeDetails({ homeworld: null }) });

        expect(section('homeworld').textContent).toContain('Not available');
        expect(section('homeworld').textContent).not.toContain("Couldn't load");
        expect(section('homeworld').querySelector('table')).toBeNull();
      });
    });
  });

  describe('films, starships and vehicles', () => {
    function craftList(title: string): HTMLElement | undefined {
      return Array.from(el().querySelectorAll<HTMLElement>('app-craft-list')).find(
        (list) => list.querySelector('h3')?.textContent?.trim() === title,
      );
    }

    it.each<DetailsState>([
      { status: 'idle' },
      { status: 'loading' },
      { status: 'notFound' },
      { status: 'error', errorMessage: 'Something went wrong loading this character.' },
    ])('are not shown while $status', async (state) => {
      await render(state);

      expect(el().querySelector('app-films')).toBeNull();
      expect(el().querySelector('app-craft-list')).toBeNull();
    });

    it('are shown below the details once loaded, in that order', async () => {
      await render({
        status: 'loaded',
        data: lukeDetails({
          films: [{ title: 'A New Hope', episodeId: 4, releaseDate: null, appearsIn: true }],
          starships: [
            {
              name: 'X-wing',
              class: 'Starfighter',
              model: 'T-65 X-wing',
              manufacturer: 'Incom Corporation',
              crew: '1',
              passengers: '0',
            },
          ],
        }),
      });

      expect(el().querySelector('app-films')?.textContent).toContain('A New Hope');
      expect(craftList('STARSHIPS')?.textContent).toContain('X-wing');
      expect(craftList('VEHICLES')?.textContent).toContain('No vehicles.');

      const order = Array.from(
        el().querySelectorAll('article, app-films, app-craft-list'),
        (node) => node.tagName.toLowerCase(),
      );
      expect(order).toEqual(['article', 'app-films', 'app-craft-list', 'app-craft-list']);
    });

    it('pass on which of them SWAPI failed to load', async () => {
      await render({
        status: 'loaded',
        data: lukeDetails({ unavailableSections: ['films', 'starships', 'vehicles'] }),
      });

      expect(el().querySelector('app-films')?.textContent).toContain("Couldn't load films.");
      expect(craftList('STARSHIPS')?.textContent).toContain("Couldn't load starships.");
      expect(craftList('VEHICLES')?.textContent).toContain("Couldn't load vehicles.");
    });
  });
});

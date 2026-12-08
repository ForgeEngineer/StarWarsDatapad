import { CharacterAttributes } from './character-attributes';
import { CraftInfo } from './craft-info';
import { FilmAppearance } from './film-appearance';
import { PlanetInfo } from './planet-info';
import { SpeciesInfo } from './species-info';

/** A section of the details that SWAPI failed to load (it is then empty or null). */
export type CharacterSection = 'species' | 'homeworld' | 'films' | 'starships' | 'vehicles';

/** `GET /api/characters/{id}`. */
export interface CharacterDetails {
  id: number;
  name: string;
  attributes: CharacterAttributes;
  species: SpeciesInfo | null;
  homeworld: PlanetInfo | null;
  films: FilmAppearance[];
  starships: CraftInfo[];
  vehicles: CraftInfo[];
  unavailableSections: CharacterSection[];
}

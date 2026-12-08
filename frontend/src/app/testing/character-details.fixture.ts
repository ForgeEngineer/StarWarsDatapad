import { CharacterDetails } from '../core/models';

/** Luke Skywalker as the API returns him: test data shared by specs. */
export function lukeDetails(overrides: Partial<CharacterDetails> = {}): CharacterDetails {
  return {
    id: 1,
    name: 'Luke Skywalker',
    attributes: {
      birthYear: '19BBY',
      gender: 'male',
      height: '172',
      mass: '77',
      eyeColor: 'blue',
      hairColor: 'blond',
      skinColor: 'fair',
    },
    species: {
      name: 'Human',
      classification: 'mammal',
      designation: 'sentient',
      averageHeight: '180',
      averageLifespan: '120',
      language: 'Galactic Basic',
      isAssumed: true,
    },
    homeworld: {
      name: 'Tatooine',
      population: '200000',
      terrain: 'desert',
      climate: 'arid',
      surfaceWater: '1',
      diameter: '10465',
      rotationPeriod: '23',
      orbitalPeriod: '304',
      gravity: '1 standard',
    },
    films: [],
    starships: [],
    vehicles: [],
    unavailableSections: [],
    ...overrides,
  };
}

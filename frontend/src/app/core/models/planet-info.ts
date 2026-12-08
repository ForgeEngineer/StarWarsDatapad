/** A character's homeworld. `null` fields mean unknown. */
export interface PlanetInfo {
  name: string;
  population: string | null;
  terrain: string | null;
  climate: string | null;
  surfaceWater: string | null;
  diameter: string | null;
  rotationPeriod: string | null;
  orbitalPeriod: string | null;
  gravity: string | null;
}

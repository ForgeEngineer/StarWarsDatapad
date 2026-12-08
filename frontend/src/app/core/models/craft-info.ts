/** A starship or vehicle. `null` fields mean unknown. */
export interface CraftInfo {
  name: string;
  class: string | null;
  model: string | null;
  manufacturer: string | null;
  crew: string | null;
  passengers: string | null;
}

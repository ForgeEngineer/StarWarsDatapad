/** A character's species. `isAssumed` is true when SWAPI listed none and the API assumed Human. */
export interface SpeciesInfo {
  name: string;
  classification: string | null;
  designation: string | null;
  averageHeight: string | null;
  averageLifespan: string | null;
  language: string | null;
  isAssumed: boolean;
}

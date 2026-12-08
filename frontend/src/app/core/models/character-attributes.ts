/** A character's own attributes. `null` means SWAPI had no value ("unknown", "n/a" or missing). */
export interface CharacterAttributes {
  birthYear: string | null;
  gender: string | null;
  height: string | null;
  mass: string | null;
  eyeColor: string | null;
  hairColor: string | null;
  skinColor: string | null;
}

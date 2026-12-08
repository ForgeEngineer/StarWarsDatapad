const NUMERALS = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX'];

/** Star Wars episode numerals, I–IX. Anything else falls back to the plain number. */
export function toRoman(n: number): string {
  return Number.isInteger(n) && n >= 1 && n <= NUMERALS.length ? NUMERALS[n - 1] : String(n);
}

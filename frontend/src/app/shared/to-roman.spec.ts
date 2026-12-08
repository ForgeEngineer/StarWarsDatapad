import { toRoman } from './to-roman';

describe('toRoman', () => {
  it.each([
    [1, 'I'],
    [2, 'II'],
    [3, 'III'],
    [4, 'IV'],
    [5, 'V'],
    [6, 'VI'],
    [7, 'VII'],
    [8, 'VIII'],
    [9, 'IX'],
  ])('converts %i to %s', (n, expected) => {
    expect(toRoman(n)).toBe(expected);
  });

  it.each([0, 10, -1, 2.5])('falls back to the plain number for %d, outside 1–9', (n) => {
    expect(toRoman(n)).toBe(String(n));
  });
});

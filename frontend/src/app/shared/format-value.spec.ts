import { formatValue } from './format-value';

describe('formatValue', () => {
  it.each([null, undefined, '', '   '])('shows %j as "Unknown"', (value) => {
    expect(formatValue(value)).toBe('Unknown');
  });

  it('shows a missing value as "Unknown" even with a unit', () => {
    expect(formatValue(null, 'cm')).toBe('Unknown');
  });

  it.each([
    ['10465', 'km', '10,465 km'],
    ['172', 'cm', '172 cm'],
    ['1,358', 'kg', '1,358 kg'],
    ['1358', 'kg', '1,358 kg'],
    ['0.5', 'kg', '0.5 kg'],
    ['78.2', 'kg', '78.2 kg'],
  ])('groups the number %j and appends the unit %j with a space', (value, unit, expected) => {
    expect(formatValue(value, unit)).toBe(expected);
  });

  it.each([
    ['200000', '200,000'],
    ['1000000000000', '1,000,000,000,000'],
  ])('groups the number %j with no unit', (value, expected) => {
    expect(formatValue(value)).toBe(expected);
  });

  it.each([
    ['1', '1%'],
    ['40', '40%'],
  ])('appends a percent unit to %j without a space', (value, expected) => {
    expect(formatValue(value, '%')).toBe(expected);
  });

  it.each([
    ['indefinite', 'yr'],
    ['1 standard', undefined],
    ['arid', undefined],
    ['19BBY', undefined],
    ['1.5 (surface), 1 standard (Cloud City)', undefined],
  ])('returns the non-numeric %j as-is, without the unit', (value, unit) => {
    expect(formatValue(value, unit)).toBe(value);
  });
});

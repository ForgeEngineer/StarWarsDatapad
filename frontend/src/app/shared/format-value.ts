/** A plain number, optionally already grouped with commas: "10465", "1,358", "0.5". */
const NUMERIC = /^-?(\d{1,3}(,\d{3})+|\d+)(\.\d+)?$/;

const GROUPED = new Intl.NumberFormat('en-US', { maximumFractionDigits: 20 });

/**
 * Formats a SWAPI value for display. Missing values read "Unknown"; numbers get en-US grouping
 * and the unit ("10,465 km", "1%"); anything else ("indefinite", "1 standard") is shown as-is,
 * without the unit, since it may not be in that unit at all.
 */
export function formatValue(value: string | null | undefined, unit?: string): string {
  const text = value?.trim();
  if (!text) {
    return 'Unknown';
  }
  if (!NUMERIC.test(text)) {
    return text;
  }

  const formatted = GROUPED.format(Number(text.replaceAll(',', '')));
  if (!unit) {
    return formatted;
  }
  return unit === '%' ? `${formatted}%` : `${formatted} ${unit}`;
}

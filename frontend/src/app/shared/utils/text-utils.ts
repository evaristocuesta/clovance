/** Folds case and accents so search matches "cafe" against "Café". */
export function normalizeForSearch(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase();
}

/** Locale-aware alphabetical comparison with natural number ordering. */
export function compareAlphabetically(left: string, right: string, language: string): number {
  return createCollator(language).compare(left, right);
}

export function createCollator(language: string): Intl.Collator {
  return new Intl.Collator(language, { numeric: true, sensitivity: 'variant' });
}

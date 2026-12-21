import { normalizeForSearch } from './text-utils';

describe('normalizeForSearch', () => {
  it('folds case and accents', () => {
    expect(normalizeForSearch('Café')).toBe('cafe');
    expect(normalizeForSearch('ÁRBOL')).toBe('arbol');
  });

  it('leaves plain text untouched', () => {
    expect(normalizeForSearch('Groceries 2')).toBe('groceries 2');
  });
});

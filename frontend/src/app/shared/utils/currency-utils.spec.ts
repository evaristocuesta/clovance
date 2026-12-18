import { formatCurrency, normalizeDisplayAmount } from './currency-utils';

const currencyOptions = [{ code: 'USD', name: 'US Dollar', symbol: '$' }];

describe('currency utils', () => {
  it('normalizes sub-cent conversion noise to zero', () => {
    expect(normalizeDisplayAmount(-4.57e-25)).toBe(0);
    expect(normalizeDisplayAmount(0.004)).toBe(0);
    expect(normalizeDisplayAmount(0.01)).toBe(0.01);
    expect(normalizeDisplayAmount(-120)).toBe(-120);
  });

  it('formats sub-cent conversion noise as zero without a negative sign', () => {
    expect(formatCurrency(-4.57e-25, 'USD', currencyOptions, 'en', true)).toBe('$0.00');
    expect(formatCurrency(0.004, 'USD', currencyOptions, 'en', true)).toBe('$0.00');
  });

  it('keeps the sign for amounts that display as non-zero', () => {
    expect(formatCurrency(-12.5, 'USD', currencyOptions, 'en', true)).toBe('-$12.50');
    expect(formatCurrency(12.5, 'USD', currencyOptions, 'en', true)).toBe('+$12.50');
  });
});

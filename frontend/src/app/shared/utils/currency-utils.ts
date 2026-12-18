import { Currency } from '@features/accounts/models/currency.model';

export const CURRENCY_STORAGE_KEY = 'summary-currency';

// Amounts below half a cent are rounding noise from currency conversion and display as 0.00.
export const MIN_DISPLAY_AMOUNT = 0.005;

export function normalizeDisplayAmount(value: number): number {
  return Math.abs(value) < MIN_DISPLAY_AMOUNT ? 0 : value;
}

type CurrencyOptions = Currency[] | Record<string, string>;

export function getCurrencySymbol(currency: string, options: CurrencyOptions): string {
  const code = currency.toUpperCase();

  if (Array.isArray(options)) {
    return options.find((option) => option.code.toUpperCase() === code)?.symbol ?? code;
  }

  return options[code] ?? code;
}

export function formatCurrency(
  value: number,
  currency: string,
  options: CurrencyOptions,
  language = 'en',
  includeSign = false,
): string {
  const symbol = getCurrencySymbol(currency, options);
  const locale = language.toLowerCase().startsWith('es') ? 'es-ES' : 'en-US';
  const normalizedValue = normalizeDisplayAmount(value);
  const parts = new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: currency.toUpperCase(),
    currencyDisplay: 'symbol',
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).formatToParts(Math.abs(normalizedValue));
  const amount = parts.map((part) => (part.type === 'currency' ? symbol : part.value)).join('');
  const sign = includeSign && normalizedValue > 0 ? '+' : normalizedValue < 0 ? '-' : '';

  return `${sign}${amount}`;
}

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';

import { Account } from '../models/account.model';
import { AccountTotals } from '../models/account-totals.model';
import { AccountService } from '../services/account.service';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import { AccountsList } from './accounts-list';

const accounts: Account[] = [
  {
    id: 'checking',
    name: 'Everyday Checking',
    type: 'Checking',
    currency: 'EUR',
    balance: 1500,
    version: 0,
  },
  {
    id: 'mortgage',
    name: 'Home Mortgage',
    type: 'Mortgage',
    currency: 'EUR',
    balance: -100000,
    version: 0,
  },
  {
    id: 'old-wallet',
    name: 'Old Wallet',
    type: 'Cash',
    currency: 'EUR',
    balance: 0,
    isDeleted: true,
    version: 0,
  },
];

const mixedCurrencyAccounts: Account[] = [
  accounts[0],
  {
    id: 'savings',
    name: 'USD Savings',
    type: 'Savings',
    currency: 'USD',
    balance: 200,
    version: 0,
  },
  accounts[1],
];

const totalsByCurrency: Record<string, AccountTotals> = {
  EUR: { currency: 'EUR', netWorth: -98500, assets: 1500, liabilities: -100000 },
  USD: { currency: 'USD', netWorth: 150, assets: 200, liabilities: -50 },
};

describe('AccountsList', () => {
  let component: AccountsList;
  let fixture: ComponentFixture<AccountsList>;
  let accountsData: Account[];
  let getAccountTotals: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    localStorage.clear();
    accountsData = accounts;
    getAccountTotals = vi.fn((currency: string) => of(totalsByCurrency[currency]));

    await TestBed.configureTestingModule({
      imports: [AccountsList],
      providers: [
        {
          provide: AccountService,
          useValue: {
            getCurrencies: () =>
              of([
                { code: 'EUR', name: 'Euro', symbol: '€' },
                { code: 'USD', name: 'US Dollar', symbol: '$' },
              ]),
            getAccounts: () => of(accountsData),
            getAccountTotals,
            deleteAccount: () => of(void 0),
            restoreAccount: () => of(void 0),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AccountsList);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows net worth, assets and liabilities in the only currency', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Net worth');
    expect(text).toContain('-€98,500.00');
    expect(text).toContain('Total assets');
    expect(text).toContain('€1,500.00');
    expect(text).toContain('Total liabilities');
    expect(text).toContain('€100,000.00');
    expect(fixture.nativeElement.querySelector('app-searchable-select')).toBeNull();
  });

  it('shows a currency selector when accounts use more than one currency and reloads totals', async () => {
    accountsData = mixedCurrencyAccounts;
    const mixedFixture = TestBed.createComponent(AccountsList);
    mixedFixture.detectChanges();
    await mixedFixture.whenStable();

    const selector = mixedFixture.debugElement.query(By.directive(SearchableSelect))
      .componentInstance as SearchableSelect;

    expect(selector).not.toBeNull();
    expect(selector.options().map((option) => option.value)).toEqual(['EUR', 'USD']);
    expect(getAccountTotals).toHaveBeenCalledWith('EUR');

    const trigger = mixedFixture.nativeElement.querySelector(
      '#accounts-currency',
    ) as HTMLButtonElement;
    trigger.click();
    mixedFixture.detectChanges();
    await mixedFixture.whenStable();

    const options = Array.from(
      document.querySelectorAll('#accounts-currency-listbox [role="option"]'),
    ) as HTMLElement[];
    const usd = options.find((option) => option.textContent?.includes('USD'));
    usd?.click();
    mixedFixture.detectChanges();
    await mixedFixture.whenStable();

    const text = mixedFixture.nativeElement.textContent as string;
    expect(getAccountTotals).toHaveBeenCalledWith('USD');
    expect(text).toContain('$150.00');
    expect(text).toContain('$200.00');
  });

  it('groups active accounts into assets and liabilities and archived accounts separately', () => {
    const text = fixture.nativeElement.textContent as string;
    const cards = Array.from(
      fixture.nativeElement.querySelectorAll('app-account-card h3'),
    ) as HTMLElement[];

    expect(text).toContain('Assets');
    expect(text).toContain('Liabilities');
    expect(text).toContain('Archived');
    expect(cards.map((card) => card.textContent?.trim())).toEqual([
      'Everyday Checking',
      'Home Mortgage',
      'Old Wallet',
    ]);
  });
});

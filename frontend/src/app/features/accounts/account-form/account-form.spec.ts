import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AccountForm } from './account-form';
import { AccountService } from '../services/account.service';

describe('AccountForm', () => {
  let component: AccountForm;
  let fixture: ComponentFixture<AccountForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountForm],
      providers: [
        {
          provide: AccountService,
          useValue: {
            getCurrencies: () => of([]),
            getAccountById: () => of({ id: '', name: '', currency: '', version: 0 }),
            updateAccount: () => of({}),
            createAccount: () => of({}),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AccountForm);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows the debt hint for loan and mortgage accounts', () => {
    component.account.update((account) => ({ ...account, type: 'Loan' }));
    expect(component.openingBalanceHint()).toBe('accounts.openingBalanceDebtHint');

    component.account.update((account) => ({ ...account, type: 'Mortgage' }));
    expect(component.openingBalanceHint()).toBe('accounts.openingBalanceDebtHint');
  });

  it('shows the credit card hint for credit cards', () => {
    component.account.update((account) => ({ ...account, type: 'CreditCard' }));

    expect(component.openingBalanceHint()).toBe('accounts.openingBalanceCreditCardHint');
  });

  it('shows no hint for asset accounts', () => {
    component.account.update((account) => ({ ...account, type: 'Checking' }));

    expect(component.openingBalanceHint()).toBeNull();
  });
});

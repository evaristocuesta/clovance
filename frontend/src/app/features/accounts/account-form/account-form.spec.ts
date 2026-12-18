import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AccountForm } from './account-form';
import { AccountService } from '../services/account.service';
import { toDateOnlyString } from '@shared/utils/date-utils';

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

  it('warns when the opening date is in the future', () => {
    const future = new Date();
    future.setDate(future.getDate() + 1);
    component.account.update((account) => ({ ...account, openingDate: toDateOnlyString(future) }));

    expect(component.openingDateIsInFuture()).toBe(true);
  });

  it('does not warn when the opening date is today or in the past', () => {
    const today = new Date();
    component.account.update((account) => ({ ...account, openingDate: toDateOnlyString(today) }));
    expect(component.openingDateIsInFuture()).toBe(false);

    const past = new Date();
    past.setDate(past.getDate() - 1);
    component.account.update((account) => ({ ...account, openingDate: toDateOnlyString(past) }));
    expect(component.openingDateIsInFuture()).toBe(false);
  });
});

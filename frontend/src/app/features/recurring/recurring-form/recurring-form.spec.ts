import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideTestTransloco } from '@testing/test-transloco';
import { of } from 'rxjs';

import { RecurringTransaction } from '../models/recurring-transaction.model';
import { RecurringTransactionService } from '../services/recurring-transaction.service';
import { RecurringForm, RecurringFormData } from './recurring-form';
import { ToastService } from '@shared/ui/toast/toast.service';

const rule: RecurringTransaction = {
  id: 'rule-1',
  type: 'Expense',
  description: 'Rent',
  amount: 750,
  principalAmount: null,
  accountId: 'checking',
  toAccountId: null,
  categoryId: 'rent-category',
  frequency: 'Monthly',
  interval: 1,
  startDate: '2026-03-01',
  endDate: null,
  lastGeneratedDate: null,
  nextOccurrenceDate: '2026-03-01',
  status: 'Active',
  lastErrorCode: null,
  version: 4,
};

const formData: RecurringFormData = {
  accounts: [
    {
      id: 'checking',
      name: 'Checking',
      type: 'Checking',
      currency: 'EUR',
      version: 0,
    },
    {
      id: 'savings',
      name: 'Savings',
      type: 'Savings',
      currency: 'EUR',
      version: 0,
    },
    {
      id: 'card',
      name: 'Credit Card',
      type: 'CreditCard',
      currency: 'EUR',
      version: 0,
    },
    {
      id: 'mortgage',
      name: 'Mortgage',
      type: 'Mortgage',
      currency: 'EUR',
      version: 0,
    },
  ],
  categories: [
    {
      id: 'rent-category',
      name: 'Rent',
      type: 'Expense',
      parentId: null,
      parentName: null,
      color: null,
      sortOrder: 0,
      isArchived: false,
      usageCount: 0,
      version: 1,
    },
  ],
};

describe('RecurringForm', () => {
  let fixture: ComponentFixture<RecurringForm>;
  let component: RecurringForm;
  let createRecurringTransaction: ReturnType<typeof vi.fn>;
  let updateRecurringTransaction: ReturnType<typeof vi.fn>;
  let close: ReturnType<typeof vi.fn>;
  let toastSuccess: ReturnType<typeof vi.fn>;

  const configure = async (data: RecurringFormData | undefined) => {
    createRecurringTransaction = vi.fn().mockReturnValue(of(rule));
    updateRecurringTransaction = vi.fn().mockReturnValue(of(rule));
    close = vi.fn();
    toastSuccess = vi.fn();

    await TestBed.configureTestingModule({
      imports: [RecurringForm],
      providers: [
        provideHttpClient(),
        provideTestTransloco(),
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close } },
        {
          provide: RecurringTransactionService,
          useValue: { createRecurringTransaction, updateRecurringTransaction },
        },
        { provide: ToastService, useValue: { success: toastSuccess } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RecurringForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  };

  it('fills the form when editing an existing rule', async () => {
    await configure({ ...formData, recurring: rule });

    expect(component.recurringForm.type().value()).toBe('Expense');
    expect(component.recurringForm.description().value()).toBe('Rent');
    expect(component.recurringForm.amount().value()).toBe(750);
    expect(component.recurringForm.accountId().value()).toBe('checking');
    expect(component.recurringForm.categoryId().value()).toBe('rent-category');
    expect(component.recurringForm.frequency().value()).toBe('Monthly');
    expect(component.recurringForm.startDate().value()).toBe('2026-03-01');
    expect((fixture.nativeElement.querySelector('#description') as HTMLInputElement).value).toBe(
      'Rent',
    );
  });

  it('shows paired account fields and hides principal and category for transfers', async () => {
    await configure({ ...formData, recurring: { ...rule, type: 'Transfer', categoryId: null } });

    expect(fixture.nativeElement.querySelector('#fromAccount')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#toAccount')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#principalAmount')).toBeNull();
    expect(fixture.nativeElement.querySelector('#category')).toBeNull();
  });

  it('shows principal for loan payments and hides category when destination is a credit card', async () => {
    await configure({
      ...formData,
      recurring: {
        ...rule,
        type: 'LoanPayment',
        toAccountId: 'card',
        principalAmount: 200,
      },
    });

    expect(fixture.nativeElement.querySelector('#principalAmount')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#toAccount')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('#category')).toBeNull();

    component.recurringForm.toAccountId().value.set('mortgage');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#category')).not.toBeNull();
  });

  it('submits a create command and closes the dialog', async () => {
    await configure(formData);

    component.recurring.set({
      type: 'Expense',
      description: 'Rent',
      amount: 750,
      principalAmount: 0,
      accountId: 'checking',
      toAccountId: '',
      categoryId: 'rent-category',
      frequency: 'Monthly',
      interval: 1,
      startDate: '2026-03-01',
      endDate: '',
      version: 0,
    });
    fixture.detectChanges();

    const form = fixture.nativeElement.querySelector('#recurring-form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await vi.waitFor(() =>
      expect(createRecurringTransaction).toHaveBeenCalledWith(
        expect.objectContaining({
          type: 'Expense',
          description: 'Rent',
          amount: 750,
          accountId: 'checking',
          categoryId: 'rent-category',
          frequency: 'Monthly',
          interval: 1,
          startDate: '2026-03-01',
          toAccountId: null,
          endDate: null,
        }),
      ),
    );

    expect(close).toHaveBeenCalledWith(true);
    expect(toastSuccess).toHaveBeenCalled();
  });
});

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DIALOG_DATA } from '@angular/cdk/dialog';
import { of } from 'rxjs';
import { TransactionService } from '../services/transaction.service';
import { Transaction } from '../models/transaction.model';

import { TransactionForm } from './transaction-form';

describe('TransactionForm', () => {
  let component: TransactionForm;
  let fixture: ComponentFixture<TransactionForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionForm],
      providers: [{ provide: DIALOG_DATA, useValue: { type: 'Income', accounts: [] } }],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionForm);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});

describe('TransactionForm submission', () => {
  let component: TransactionForm;
  let fixture: ComponentFixture<TransactionForm>;
  let createTransaction: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    createTransaction = vi.fn().mockReturnValue(of({}));

    await TestBed.configureTestingModule({
      imports: [TransactionForm],
      providers: [
        { provide: DIALOG_DATA, useValue: { type: 'Income', accounts: [] } },
        {
          provide: TransactionService,
          useValue: { createTransaction, getTransactionById: vi.fn() },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('sends the description typed in the autocomplete to the API', async () => {
    component.transaction.update((transaction) => ({
      ...transaction,
      date: new Date('2026-12-01'),
      description: 'Compra manual',
      amount: 10,
      accountId: 'acc-1',
    }));
    fixture.detectChanges();

    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    await vi.waitFor(() =>
      expect(createTransaction).toHaveBeenCalledWith(
        expect.objectContaining({ description: 'Compra manual' }),
      ),
    );
  });
});

describe('TransactionForm editing a transaction changed elsewhere', () => {
  let component: TransactionForm;
  let fixture: ComponentFixture<TransactionForm>;

  // What the in-memory list still holds, and what the API has since it was last saved
  // elsewhere. Editing from the stale copy is what produced the permanent 409.
  const staleTransaction: Transaction = {
    id: 'tx-1',
    accountId: 'acc-1',
    accountName: 'Main account',
    currency: 'EUR',
    amount: 100,
    date: new Date('2026-01-15'),
    description: 'Salary',
    type: 'Income',
    version: 1,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionForm],
      providers: [
        {
          provide: DIALOG_DATA,
          useValue: { transaction: staleTransaction, type: 'Income', accounts: [] },
        },
        {
          provide: TransactionService,
          useValue: {
            getTransactionById: () =>
              of({ ...staleTransaction, description: 'Salary updated', version: 7 }),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionForm);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('re-reads the transaction so the save is not based on a stale version', () => {
    expect(component.transaction().version).toBe(7);
    expect(component.transaction().description).toBe('Salary updated');
  });
});

describe('TransactionForm category suggestion', () => {
  const suggestion = {
    description: 'Mercadona',
    lastUsed: '2026-12-01',
    usageCount: 4,
    categoryId: 'cat-1',
    categoryName: 'Groceries',
    categoryColor: '#22C55E',
  };

  let component: TransactionForm;
  let fixture: ComponentFixture<TransactionForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionForm],
      providers: [
        { provide: DIALOG_DATA, useValue: { type: 'Expense', accounts: [] } },
        {
          provide: TransactionService,
          useValue: { createTransaction: vi.fn(), getTransactionById: vi.fn() },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('preselects the suggested category when the field is untouched', () => {
    component.onSuggestionSelected(suggestion);

    expect(component.transaction().categoryId).toBe('cat-1');
    expect(component.suggestedCategory()?.name).toBe('Groceries');
  });

  it('does not override an explicit category choice', () => {
    component.onCategoryChange();

    component.onSuggestionSelected(suggestion);

    expect(component.transaction().categoryId).toBe('');
    expect(component.suggestedCategory()).toBeNull();
  });

  it('treats choosing Uncategorized as an explicit choice', () => {
    component.onCategoryChange();

    component.onSuggestionSelected(suggestion);

    expect(component.categoryTouched()).toBe(true);
    expect(component.transaction().categoryId).toBe('');
  });

  it('clears the hint when the user edits the category', () => {
    component.onSuggestionSelected(suggestion);

    component.onCategoryChange();

    expect(component.suggestedCategory()).toBeNull();
  });
});

describe('TransactionForm suggestion while editing', () => {
  const storedTransaction: Transaction = {
    id: 'tx-2',
    accountId: 'acc-1',
    accountName: 'Main account',
    currency: 'EUR',
    amount: 20,
    date: new Date('2026-02-01'),
    description: 'Mercadona',
    type: 'Expense',
    categoryId: 'cat-existing',
    version: 1,
  };

  it('never replaces the stored category with a suggestion', async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionForm],
      providers: [
        {
          provide: DIALOG_DATA,
          useValue: { transaction: storedTransaction, type: 'Expense', accounts: [] },
        },
        {
          provide: TransactionService,
          useValue: {
            getTransactionById: () => of(storedTransaction),
            createTransaction: vi.fn(),
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(TransactionForm);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.onSuggestionSelected({
      description: 'Mercadona',
      lastUsed: '2026-12-01',
      usageCount: 4,
      categoryId: 'cat-1',
      categoryName: 'Groceries',
      categoryColor: '#22C55E',
    });

    expect(component.transaction().categoryId).toBe('cat-existing');
    expect(component.suggestedCategory()).toBeNull();
  });
});

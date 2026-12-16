import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Transaction } from '../models/transaction.model';
import { TransactionCard } from './transaction-card';

const baseTransaction: Transaction = {
  id: 'tx-1',
  accountId: 'acc-1',
  accountName: 'Main account',
  currency: 'EUR',
  amount: 100,
  date: new Date(),
  description: 'Test transaction',
  type: 'Income',
  version: 0,
};

describe('TransactionCard', () => {
  let component: TransactionCard;
  let fixture: ComponentFixture<TransactionCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionCard],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionCard);
    fixture.componentRef.setInput('transaction', baseTransaction);
    fixture.componentRef.setInput('currencySymbolMap', { EUR: '?' });
    fixture.detectChanges();
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  async function setTransaction(overrides: Partial<Transaction>): Promise<void> {
    fixture.componentRef.setInput('transaction', { ...baseTransaction, ...overrides });
    fixture.detectChanges();
    await fixture.whenStable();
  }

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows the category name and inherited color for a categorized expense', async () => {
    await setTransaction({
      type: 'Expense',
      amount: -50,
      description: 'Weekly groceries',
      categoryName: 'Groceries',
      categoryColor: '#22C55E',
      parentCategoryId: 'everyday',
      parentCategoryName: 'Everyday',
    });

    const badge = fixture.nativeElement.querySelector('span[title]') as HTMLElement | null;

    expect(badge).not.toBeNull();
    expect(badge?.textContent).toContain('Groceries');
    expect(badge?.getAttribute('title')).toBe('Everyday · Groceries');
    const dot = badge?.querySelector('span[style]') as HTMLElement;
    expect(dot.style.backgroundColor).toBe('rgb(34, 197, 94)');
  });

  it('shows Uncategorized for an uncategorized income', () => {
    expect(fixture.nativeElement.textContent).toContain('Uncategorized');
    expect(fixture.nativeElement.querySelector('span[title]')).toBeNull();
  });

  it('shows Uncategorized for an uncategorized loan payment', async () => {
    await setTransaction({ type: 'LoanPayment', amount: -120, description: 'Mortgage payment' });

    expect(fixture.nativeElement.textContent).toContain('Uncategorized');
  });

  it('does not show a category badge for transfers or opening balances', async () => {
    for (const type of ['Transfer', 'OpeningBalance'] as const) {
      await setTransaction({ type, description: `${type} transaction` });

      expect(fixture.nativeElement.textContent).not.toContain('Uncategorized');
      expect(fixture.nativeElement.querySelector('span[title]')).toBeNull();
    }
  });

  it('falls back to the neutral gray dot when the category has no color', async () => {
    await setTransaction({
      type: 'Expense',
      amount: -20,
      categoryName: 'Other',
      categoryColor: null,
    });

    const badge = fixture.nativeElement.querySelector('span[title]') as HTMLElement | null;
    const dot = badge?.querySelector('span[style]') as HTMLElement;

    expect(badge?.textContent).toContain('Other');
    expect(badge?.getAttribute('title')).toBe('Other');
    expect(dot.style.backgroundColor).toBe('rgb(148, 163, 184)');
  });
});

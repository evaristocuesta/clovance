import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { RecurringTransaction } from '../models/recurring-transaction.model';
import { RecurringTransactionService } from './recurring-transaction.service';

const rule: RecurringTransaction = {
  id: 'rule-1',
  type: 'Expense',
  description: 'Rent',
  amount: 750,
  principalAmount: null,
  accountId: 'acc-1',
  toAccountId: null,
  categoryId: 'cat-1',
  frequency: 'Monthly',
  interval: 1,
  startDate: '2026-03-01',
  endDate: null,
  lastGeneratedDate: null,
  nextOccurrenceDate: '2026-03-01',
  status: 'Active',
  lastErrorCode: null,
  version: 0,
};

describe('RecurringTransactionService', () => {
  let service: RecurringTransactionService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(RecurringTransactionService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('gets all recurring transactions', () => {
    let result: RecurringTransaction[] | undefined;

    service.getRecurringTransactions().subscribe((rules) => (result = rules));

    const request = httpTesting.expectOne('/api/recurring-transactions');
    expect(request.request.method).toBe('GET');
    request.flush([rule]);

    expect(result).toEqual([rule]);
  });

  it('gets a recurring transaction by id', () => {
    let result: RecurringTransaction | undefined;

    service.getRecurringTransactionById('rule-1').subscribe((value) => (result = value));

    const request = httpTesting.expectOne('/api/recurring-transactions/rule-1');
    expect(request.request.method).toBe('GET');
    request.flush(rule);

    expect(result).toEqual(rule);
  });

  it('creates a recurring transaction', () => {
    let result: RecurringTransaction | undefined;
    const command = {
      type: 'Expense' as const,
      description: 'Rent',
      amount: 750,
      principalAmount: null,
      accountId: 'acc-1',
      toAccountId: null,
      categoryId: 'cat-1',
      frequency: 'Monthly' as const,
      interval: 1,
      startDate: '2026-03-01',
      endDate: null,
    };

    service.createRecurringTransaction(command).subscribe((value) => (result = value));

    const request = httpTesting.expectOne('/api/recurring-transactions');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(command);
    request.flush(rule);

    expect(result).toEqual(rule);
  });

  it('updates a recurring transaction with its version', () => {
    const command = {
      type: 'Expense' as const,
      description: 'Rent updated',
      amount: 800,
      principalAmount: null,
      accountId: 'acc-1',
      toAccountId: null,
      categoryId: null,
      frequency: 'Monthly' as const,
      interval: 2,
      startDate: '2026-03-01',
      endDate: null,
      version: 3,
    };

    service.updateRecurringTransaction('rule-1', command).subscribe();

    const request = httpTesting.expectOne('/api/recurring-transactions/rule-1');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(command);
    request.flush({ ...rule, description: 'Rent updated' });
  });

  it('pauses a recurring transaction', () => {
    service.pauseRecurringTransaction('rule-1').subscribe();

    const request = httpTesting.expectOne('/api/recurring-transactions/rule-1/pause');
    expect(request.request.method).toBe('POST');
    request.flush({ ...rule, status: 'Paused' });
  });

  it('resumes a recurring transaction', () => {
    service.resumeRecurringTransaction('rule-1').subscribe();

    const request = httpTesting.expectOne('/api/recurring-transactions/rule-1/resume');
    expect(request.request.method).toBe('POST');
    request.flush({ ...rule, status: 'Active' });
  });

  it('deletes a recurring transaction', () => {
    service.deleteRecurringTransaction('rule-1').subscribe();

    const request = httpTesting.expectOne('/api/recurring-transactions/rule-1');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});

export type RecurringTransactionType = 'Income' | 'Expense' | 'Transfer' | 'LoanPayment';

export type RecurringFrequency = 'Daily' | 'Weekly' | 'Monthly' | 'Yearly';

export type RecurringTransactionStatus = 'Active' | 'Paused' | 'NeedsAttention' | 'Completed';

export interface RecurringTransaction {
  id: string;
  type: RecurringTransactionType;
  description: string;
  /** Positive magnitude. The transaction sign is determined by the type when generated. */
  amount: number;
  principalAmount: number | null;
  accountId: string;
  toAccountId: string | null;
  categoryId: string | null;
  frequency: RecurringFrequency;
  interval: number;
  startDate: string;
  endDate: string | null;
  lastGeneratedDate: string | null;
  nextOccurrenceDate: string | null;
  status: RecurringTransactionStatus;
  lastErrorCode: string | null;
  /** Optimistic concurrency token. Sent back on update so a stale edit is refused. */
  version: number;
}

export interface SaveRecurringTransactionCommand {
  type: RecurringTransactionType;
  description: string;
  amount: number;
  principalAmount?: number | null;
  accountId: string;
  toAccountId?: string | null;
  categoryId?: string | null;
  frequency: RecurringFrequency;
  interval: number;
  startDate: string;
  endDate?: string | null;
  /** Only sent when updating an existing rule. */
  version?: number;
}

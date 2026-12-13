export interface Transaction {
  id: string;
  accountId: string;
  accountName: string;
  currency: string;
  amount: number;
  principalAmount?: number;
  date: Date;
  description: string;
  type: 'Income' | 'Expense' | 'Transfer' | 'OpeningBalance' | 'LoanPayment';
  relatedTransactionId?: string;
  categoryId?: string | null;
  categoryName?: string | null;
  categoryColor?: string | null;
  parentCategoryId?: string | null;
  parentCategoryName?: string | null;
  /** Optimistic concurrency token. Sent back on update so a stale edit is refused. */
  version: number;
}

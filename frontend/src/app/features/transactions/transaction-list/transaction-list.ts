import { afterNextRender, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import type { LoanPaymentFormData } from '../loan-payment-form/loan-payment-form';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
import { Icon } from '@shared/ui/icon/icon';
import { TransactionCard } from '../transaction-card/transaction-card';
import { DialogRef } from '@angular/cdk/dialog';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  Observable,
  auditTime,
  distinctUntilChanged,
  filter,
  finalize,
  fromEvent,
  map,
  of,
  take,
  tap,
} from 'rxjs';
import { Transaction } from '../models/transaction.model';
import { TransactionFilters, TransactionService } from '../services/transaction.service';
import { AccountService } from '@features/accounts/services/account.service';
import { TransactionsFilter } from '../transactions-filter/transactions-filter';
import { TransactionForm, TransactionFormData } from '../transaction-form/transaction-form';
import { TransferForm, TransferFormData } from '../transfer-form/transfer-form';
import { ConfirmDialog } from '@shared/ui/confirm-dialog/confirm-dialog';
import { LoanPaymentForm } from '../loan-payment-form/loan-payment-form';
import { DialogService } from '@shared/ui/dialog/dialog.service';
import { ToastService } from '@shared/ui/toast/toast.service';

@Component({
  selector: 'app-transaction-list',
  imports: [TranslocoModule, Icon, TransactionCard, TransactionsFilter],
  templateUrl: './transaction-list.html',
  styleUrl: './transaction-list.css',
})
export class TransactionList {
  private static readonly PAGE_SIZE = 20;
  private static readonly SCROLL_THRESHOLD_PX = 280;

  private readonly accountService = inject(AccountService);
  private readonly transactionService = inject(TransactionService);
  private readonly destroyRef = inject(DestroyRef);
  readonly translocoService = inject(TranslocoService);
  private readonly dialogService = inject(DialogService);
  private readonly toastService = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  protected readonly initialAccountId = signal(this.route.snapshot.queryParamMap.get('accountId'));
  private readonly cursorDate = signal<string | null>(null);
  private readonly cursorId = signal<string | null>(null);
  protected readonly hasMoreTransactions = signal(true);
  protected readonly isLoadingTransactions = signal(false);
  private readonly activeFilters = signal<TransactionFilters>({});

  readonly currencies = toSignal(this.accountService.getCurrencies(), { initialValue: [] });
  readonly language = toSignal(this.translocoService.langChanges$, {
    initialValue: this.translocoService.getActiveLang(),
  });
  readonly accounts = toSignal(this.accountService.getAccounts(), { initialValue: [] });
  protected readonly transactions = signal<Transaction[] | null>(null);

  readonly currencySymbolMap = computed(() =>
    Object.fromEntries(this.currencies().map((c) => [c.code.toUpperCase(), c.symbol])),
  );

  constructor() {
    const initialAccountId = this.initialAccountId();
    if (initialAccountId) {
      this.activeFilters.set({ accountId: initialAccountId });
    }

    this.refreshTransactions();
    afterNextRender(() => this.setupScrollPagination());
  }

  private refreshTransactions(): void {
    this.cursorDate.set(null);
    this.cursorId.set(null);
    this.hasMoreTransactions.set(true);
    this.transactions.set(null);
    this.loadNextPage();
  }

  private setupScrollPagination(): void {
    fromEvent(window, 'scroll')
      .pipe(
        auditTime(120),
        map(() => this.isNearBottom()),
        distinctUntilChanged(),
        filter((isNearBottom) => isNearBottom),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.loadNextPage());
  }

  private isNearBottom(): boolean {
    const scrollPosition = window.scrollY + window.innerHeight;
    const fullHeight = document.documentElement.scrollHeight;

    return scrollPosition >= fullHeight - TransactionList.SCROLL_THRESHOLD_PX;
  }

  private loadNextPage(): void {
    if (!this.hasMoreTransactions() || this.isLoadingTransactions()) {
      return;
    }

    this.isLoadingTransactions.set(true);

    this.transactionService
      .getTransactionsPage({
        ...this.activeFilters(),
        cursorDate: this.cursorDate(),
        cursorId: this.cursorId(),
        pageSize: TransactionList.PAGE_SIZE,
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isLoadingTransactions.set(false)),
      )
      .subscribe({
        next: (page) => {
          const sortedPage = [...page.items].sort((a, b) => {
            const dateComparison = b.date.getTime() - a.date.getTime();
            if (dateComparison !== 0) {
              return dateComparison;
            }

            return b.id.localeCompare(a.id);
          });

          this.transactions.update((current) =>
            current ? [...current, ...sortedPage] : sortedPage,
          );
          this.hasMoreTransactions.set(page.hasMore);
          this.cursorDate.set(page.nextCursorDate);
          this.cursorId.set(page.nextCursorId);
        },
        error: () => {
          if (this.transactions() === null) {
            this.transactions.set([]);
          }
        },
      });
  }

  onApplyFilters(filters: TransactionFilters): void {
    this.activeFilters.set(filters);
    this.refreshTransactions();
  }

  onAddLoanPayment(): void {
    const dialogData: LoanPaymentFormData = {
      accounts: this.accounts(),
    };

    const dialogRef = this.dialogService.open<boolean>(LoanPaymentForm, {
      data: dialogData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  onAddTransfer(): void {
    const dialogData: TransferFormData = {
      accounts: this.accounts(),
    };

    const dialogRef = this.dialogService.open<boolean>(TransferForm, {
      height: 'auto',
      data: dialogData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  onAddExpense(): void {
    const dialogData: TransactionFormData = {
      type: 'Expense',
      accounts: this.accounts(),
    };

    const dialogRef = this.dialogService.open<boolean>(TransactionForm, {
      height: 'auto',
      data: dialogData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  onAddIncome(): void {
    const dialogData: TransactionFormData = {
      type: 'Income',
      accounts: this.accounts(),
    };

    const dialogRef = this.dialogService.open<boolean>(TransactionForm, {
      height: 'auto',
      data: dialogData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  private refreshOnDialogSuccess(dialogRef: DialogRef<boolean>): void {
    dialogRef.closed
      .pipe(
        take(1),
        filter((result): result is true => result === true),
        tap(() => this.refreshTransactions()),
      )
      .subscribe();
  }

  onEdit(transaction: Transaction): void {
    if (transaction.type === 'Transfer') {
      this.editTransfer(transaction);
    } else if (transaction.type === 'LoanPayment') {
      this.editLoanPayment(transaction);
    } else {
      this.editTransaction(transaction);
    }
  }

  onDelete(transactionId: string): void {
    const description =
      this.transactions()?.find((transaction) => transaction.id === transactionId)?.description ||
      '';

    const dialogRef = this.dialogService.open(ConfirmDialog, {
      height: 'auto',
      data: {
        title: this.translocoService.translate('transactions.confirmDeleteTitle'),
        message: this.translocoService.translate('transactions.confirmDeleteMessage', {
          description,
        }),
        confirmText: this.translocoService.translate('transactions.delete'),
        confirmIcon: 'trash-bin',
        cancelText: this.translocoService.translate('transactions.cancel'),
        danger: true,
      },
    });

    dialogRef.closed.subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }

      this.transactionService.deleteTransaction(transactionId).subscribe({
        next: () => {
          this.refreshTransactions();
          this.toastService.success(this.translocoService.translate('transactions.deleted'));
        },
        error: (error) => {
          // A toast is already shown by the global HTTP error interceptor; this is just for debugging.
          console.error('Error deleting transaction:', error);
        },
      });
    });
  }

  private buildTransferDialogData(
    transaction: Transaction,
    relatedTransaction?: Transaction,
  ): TransferFormData {
    return {
      accounts: this.accounts(),
      ...(relatedTransaction
        ? {
            toTransaction: transaction.amount < 0 ? relatedTransaction : transaction,
            fromTransaction: transaction.amount < 0 ? transaction : relatedTransaction,
          }
        : {}),
    };
  }

  private buildLoanPaymentDialogData(
    transaction: Transaction,
    relatedTransaction?: Transaction,
  ): LoanPaymentFormData {
    return {
      accounts: this.accounts(),
      ...(relatedTransaction
        ? {
            toTransaction: transaction.amount < 0 ? relatedTransaction : transaction,
            fromTransaction: transaction.amount < 0 ? transaction : relatedTransaction,
          }
        : {}),
    };
  }

  private editTransaction(transaction: Transaction) {
    const dialogData: TransactionFormData = {
      transaction,
      type: transaction.type,
      accounts: this.accounts(),
    };

    const dialogRef = this.dialogService.open<boolean>(TransactionForm, {
      height: 'auto',
      data: dialogData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  private getRelatedTransaction(relatedTransactionId: string): Observable<Transaction> {
    const relatedTransaction = this.transactions()?.find((t) => t.id === relatedTransactionId);

    return relatedTransaction
      ? of(relatedTransaction)
      : this.transactionService.getTransactionById(relatedTransactionId);
  }

  private editTransfer(transaction: Transaction) {
    if (!transaction.relatedTransactionId) {
      return;
    }

    this.getRelatedTransaction(transaction.relatedTransactionId).subscribe((relatedTransaction) => {
      const dialogRef = this.dialogService.open<boolean>(TransferForm, {
        height: 'auto',
        data: this.buildTransferDialogData(transaction, relatedTransaction),
      });

      this.refreshOnDialogSuccess(dialogRef);
    });
  }

  private editLoanPayment(transaction: Transaction) {
    if (!transaction.relatedTransactionId) {
      return;
    }

    this.getRelatedTransaction(transaction.relatedTransactionId).subscribe((relatedTransaction) => {
      const dialogRef = this.dialogService.open<boolean>(LoanPaymentForm, {
        data: this.buildLoanPaymentDialogData(transaction, relatedTransaction),
      });

      this.refreshOnDialogSuccess(dialogRef);
    });
  }
}

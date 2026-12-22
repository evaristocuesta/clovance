import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { catchError, filter, of, take, tap } from 'rxjs';
import { DialogRef } from '@angular/cdk/dialog';
import { AccountService } from '@features/accounts/services/account.service';
import { Account } from '@features/accounts/models/account.model';
import { Category } from '@features/categories/models/category.model';
import { CategoryService } from '@features/categories/services/category.service';
import { ConfirmDialog } from '@shared/ui/confirm-dialog/confirm-dialog';
import { DialogService } from '@shared/ui/dialog/dialog.service';
import { Icon } from '@shared/ui/icon/icon';
import { ToastService } from '@shared/ui/toast/toast.service';
import { formatCurrency } from '@shared/utils/currency-utils';
import { RecurringTransaction } from '../models/recurring-transaction.model';
import { RecurringForm, RecurringFormData } from '../recurring-form/recurring-form';
import { RecurringTransactionService } from '../services/recurring-transaction.service';

@Component({
  selector: 'app-recurring',
  imports: [TranslocoDirective, Icon],
  templateUrl: './recurring.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Recurring implements OnInit {
  private static readonly DEFAULT_CATEGORY_COLOR = '#94A3B8';
  private static readonly CATEGORIZABLE_TYPES: ReadonlySet<RecurringTransaction['type']> = new Set([
    'Income',
    'Expense',
    'LoanPayment',
  ]);

  private readonly recurringService = inject(RecurringTransactionService);
  private readonly accountService = inject(AccountService);
  private readonly categoryService = inject(CategoryService);
  private readonly dialogService = inject(DialogService);
  private readonly toastService = inject(ToastService);
  private readonly translocoService = inject(TranslocoService);

  readonly language = toSignal(this.translocoService.langChanges$, {
    initialValue: this.translocoService.getActiveLang(),
  });

  readonly rules = signal<RecurringTransaction[] | null>(null);
  readonly loading = computed(() => this.rules() === null);
  readonly rulesList = computed(() => this.rules() ?? []);
  readonly errorMessage = signal('');

  readonly accounts = toSignal(
    this.accountService.getAccounts().pipe(catchError(() => of([] as Account[]))),
    { initialValue: [] as Account[] },
  );

  readonly currencies = toSignal(
    this.accountService.getCurrencies().pipe(catchError(() => of([]))),
    { initialValue: [] },
  );

  readonly categories = toSignal(
    this.categoryService.getCategories().pipe(catchError(() => of([] as Category[]))),
    { initialValue: [] as Category[] },
  );

  private readonly currencySymbols = computed(() =>
    Object.fromEntries(
      this.currencies().map((currency) => [currency.code.toUpperCase(), currency.symbol]),
    ),
  );

  private readonly accountNames = computed(
    () => new Map(this.accounts().map((account) => [account.id, account.name])),
  );

  private readonly categoriesById = computed(
    () => new Map(this.categories().map((category) => [category.id, category])),
  );

  ngOnInit(): void {
    this.loadRules();
  }

  protected accountName(accountId: string): string {
    this.language();
    return (
      this.accountNames().get(accountId) ??
      this.translocoService.translate('recurringTransactions.unknownAccount')
    );
  }

  protected canHaveCategory(rule: RecurringTransaction): boolean {
    return Recurring.CATEGORIZABLE_TYPES.has(rule.type);
  }

  protected categoryName(categoryId: string | null): string | null {
    if (!categoryId) {
      return null;
    }

    this.language();
    return (
      this.categoriesById().get(categoryId)?.name ??
      this.translocoService.translate('recurringTransactions.unknownCategory')
    );
  }

  protected categoryColor(categoryId: string | null): string {
    const category = categoryId ? this.categoriesById().get(categoryId) : null;
    const parent = category?.parentId ? this.categoriesById().get(category.parentId) : null;

    return category?.color?.trim() || parent?.color?.trim() || Recurring.DEFAULT_CATEGORY_COLOR;
  }

  protected categoryTitle(categoryId: string | null): string | null {
    const name = this.categoryName(categoryId);

    if (!name) {
      return null;
    }

    const category = categoryId ? this.categoriesById().get(categoryId) : null;
    const parentName =
      category?.parentName?.trim() ||
      (category?.parentId ? this.categoriesById().get(category.parentId)?.name : null);

    return parentName ? `${parentName} · ${name}` : name;
  }

  protected formattedAmount(rule: RecurringTransaction): string {
    const account = this.accounts().find((candidate) => candidate.id === rule.accountId);

    if (!account) {
      return rule.amount.toFixed(2);
    }

    return formatCurrency(rule.amount, account.currency, this.currencySymbols(), this.language());
  }

  protected amountClass(rule: RecurringTransaction): string {
    if (rule.type === 'Income') {
      return 'text-primary-700 dark:text-primary-400';
    }

    if (rule.type === 'Expense') {
      return 'text-red-700 dark:text-red-400';
    }

    return 'text-gray-900 dark:text-white';
  }

  protected statusBadgeClass(rule: RecurringTransaction): string {
    const base = 'inline-flex items-center rounded-full px-2.5 py-1 text-xs font-medium';

    switch (rule.status) {
      case 'Active':
        return `${base} bg-primary-100 text-primary-700 dark:bg-primary-900/40 dark:text-primary-300`;
      case 'Paused':
        return `${base} bg-amber-100 text-amber-800 dark:bg-amber-900/40 dark:text-amber-300`;
      case 'NeedsAttention':
        return `${base} bg-red-100 text-red-700 dark:bg-red-900/40 dark:text-red-300`;
      default:
        return `${base} bg-gray-100 text-gray-600 dark:bg-gray-700 dark:text-gray-300`;
    }
  }

  protected frequencyLabel(rule: RecurringTransaction): string {
    this.language();
    const singularKey = {
      Daily: 'daily',
      Weekly: 'weekly',
      Monthly: 'monthly',
      Yearly: 'yearly',
    }[rule.frequency];
    const pluralKey = {
      Daily: 'everyDays',
      Weekly: 'everyWeeks',
      Monthly: 'everyMonths',
      Yearly: 'everyYears',
    }[rule.frequency];

    if (rule.interval === 1) {
      return this.translocoService.translate(`recurringTransactions.frequencies.${singularKey}`);
    }

    return this.translocoService.translate(`recurringTransactions.frequencies.${pluralKey}`, {
      count: rule.interval,
    });
  }

  protected formatDate(value: string | null): string {
    if (!value) {
      return '';
    }

    const [year, month, day] = value.slice(0, 10).split('-').map(Number);

    if (!year || !month || !day) {
      return value;
    }

    const locale = this.language().toLowerCase().startsWith('es') ? 'es-ES' : 'en-US';

    return new Intl.DateTimeFormat(locale, {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    }).format(new Date(year, month - 1, day));
  }

  protected onAdd(): void {
    const dialogRef = this.dialogService.open<boolean>(RecurringForm, {
      height: 'auto',
      data: {
        accounts: this.accounts(),
        categories: this.categories(),
      } satisfies RecurringFormData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  protected onEdit(rule: RecurringTransaction): void {
    const dialogRef = this.dialogService.open<boolean>(RecurringForm, {
      height: 'auto',
      data: {
        recurring: rule,
        accounts: this.accounts(),
        categories: this.categories(),
      } satisfies RecurringFormData,
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  protected onPause(rule: RecurringTransaction): void {
    this.recurringService.pauseRecurringTransaction(rule.id).subscribe({
      next: () => {
        this.toastService.success(
          this.translocoService.translate('recurringTransactions.pausedMessage'),
        );
        this.loadRules();
      },
      error: () => {
        // The global error interceptor already shows the translated toast.
      },
    });
  }

  protected onResume(rule: RecurringTransaction): void {
    this.recurringService.resumeRecurringTransaction(rule.id).subscribe({
      next: () => {
        this.toastService.success(
          this.translocoService.translate('recurringTransactions.resumedMessage'),
        );
        this.loadRules();
      },
      error: () => {
        // The global error interceptor already shows the translated toast.
      },
    });
  }

  protected onDelete(rule: RecurringTransaction): void {
    const dialogRef = this.dialogService.open(ConfirmDialog, {
      height: 'auto',
      data: {
        title: this.translocoService.translate('recurringTransactions.confirmDelete.title'),
        message: this.translocoService.translate('recurringTransactions.confirmDelete.message', {
          description: rule.description,
        }),
        confirmText: this.translocoService.translate('recurringTransactions.confirmDelete.confirm'),
        confirmIcon: 'trash-bin',
        cancelText: this.translocoService.translate('transactions.cancel'),
        danger: true,
      },
    });

    dialogRef.closed.subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }

      this.recurringService.deleteRecurringTransaction(rule.id).subscribe({
        next: () => {
          this.toastService.success(
            this.translocoService.translate('recurringTransactions.deletedMessage'),
          );
          this.loadRules();
        },
        error: () => {
          // The global error interceptor already shows the translated toast.
        },
      });
    });
  }

  private loadRules(): void {
    this.errorMessage.set('');

    this.recurringService.getRecurringTransactions().subscribe({
      next: (rules) => this.rules.set(rules),
      error: (error: { error?: { errorCode?: string } }) => {
        this.errorMessage.set(error?.error?.errorCode ?? 'recurringTransactions.form.serverError');
        this.rules.set([]);
      },
    });
  }

  private refreshOnDialogSuccess(dialogRef: DialogRef<boolean>): void {
    dialogRef.closed
      .pipe(
        take(1),
        filter((result): result is boolean => result === true),
        tap(() => this.loadRules()),
      )
      .subscribe();
  }
}

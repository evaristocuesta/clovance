import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { FormField, FormRoot, form, maxLength, required, validate } from '@angular/forms/signals';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { Account } from '@features/accounts/models/account.model';
import { Category } from '@features/categories/models/category.model';
import { CategoryPicker } from '@features/categories/category-picker/category-picker';
import { DescriptionAutocomplete } from '@features/transactions/description-autocomplete/description-autocomplete';
import { Dialog } from '@shared/ui/dialog/dialog';
import { Icon } from '@shared/ui/icon/icon';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import type { SearchableSelectOption } from '@shared/ui/searchable-select/searchable-select';
import { ToastService } from '@shared/ui/toast/toast.service';
import { toDateOnlyString } from '@shared/utils/date-utils';
import {
  RecurringFrequency,
  RecurringTransaction,
  RecurringTransactionType,
  SaveRecurringTransactionCommand,
} from '../models/recurring-transaction.model';
import { RecurringTransactionService } from '../services/recurring-transaction.service';

export interface RecurringFormData {
  recurring?: RecurringTransaction;
  accounts: Account[];
  categories: Category[];
}

interface RecurringFormValue {
  type: RecurringTransactionType;
  description: string;
  amount: number;
  principalAmount: number;
  accountId: string;
  toAccountId: string;
  categoryId: string;
  frequency: RecurringFrequency;
  interval: number;
  startDate: string;
  endDate: string;
  version: number;
}

@Component({
  selector: 'app-recurring-form',
  imports: [
    TranslocoDirective,
    FormField,
    FormRoot,
    Icon,
    Dialog,
    SearchableSelect,
    CategoryPicker,
    DescriptionAutocomplete,
  ],
  templateUrl: './recurring-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecurringForm implements OnInit {
  errorMessage = signal('');

  private readonly recurringService = inject(RecurringTransactionService);
  private readonly toastService = inject(ToastService);
  private readonly translocoService = inject(TranslocoService);

  dialogRef = inject<DialogRef<boolean>>(DialogRef);
  data = inject<RecurringFormData | undefined>(DIALOG_DATA, { optional: true });

  readonly typeOptions: readonly SearchableSelectOption[] = [
    { value: 'Expense', labelKey: 'recurringTransactions.types.Expense' },
    { value: 'Income', labelKey: 'recurringTransactions.types.Income' },
    { value: 'LoanPayment', labelKey: 'recurringTransactions.types.LoanPayment' },
    { value: 'Transfer', labelKey: 'recurringTransactions.types.Transfer' },
  ];

  readonly frequencyOptions: readonly SearchableSelectOption[] = [
    { value: 'Daily', labelKey: 'recurringTransactions.frequencies.dailyLabel' },
    { value: 'Weekly', labelKey: 'recurringTransactions.frequencies.weeklyLabel' },
    { value: 'Monthly', labelKey: 'recurringTransactions.frequencies.monthlyLabel' },
    { value: 'Yearly', labelKey: 'recurringTransactions.frequencies.yearlyLabel' },
  ];

  recurring = signal<RecurringFormValue>({
    type: 'Expense',
    description: '',
    amount: 0,
    principalAmount: 0,
    accountId: '',
    toAccountId: '',
    categoryId: '',
    frequency: 'Monthly',
    interval: 1,
    startDate: toDateOnlyString(new Date()),
    endDate: '',
    version: 0,
  });

  recurringForm = form(
    this.recurring,
    (schemaPath) => {
      required(schemaPath.description, {
        message: 'recurringTransactions.form.validation.descriptionRequired',
      });
      maxLength(schemaPath.description, 250, {
        message: 'recurringTransactions.form.validation.descriptionMaxLength',
      });

      validate(schemaPath.amount, ({ value }) => {
        const amount = value();

        if (!amount) {
          return {
            kind: 'amountRequired',
            message: 'recurringTransactions.form.validation.amountRequired',
          };
        }

        if (amount <= 0) {
          return {
            kind: 'amountGreaterThanZero',
            message: 'recurringTransactions.form.validation.amountGreaterThanZero',
          };
        }

        return null;
      });

      validate(schemaPath.accountId, ({ value, valueOf }) => {
        const accountId = value();
        const type = valueOf(schemaPath.type);

        if (type === 'Transfer' || type === 'LoanPayment') {
          return accountId
            ? null
            : {
                kind: 'fromAccountRequired',
                message: 'recurringTransactions.form.validation.fromAccountRequired',
              };
        }

        return accountId
          ? null
          : {
              kind: 'accountRequired',
              message: 'recurringTransactions.form.validation.accountRequired',
            };
      });

      validate(schemaPath.toAccountId, ({ value, valueOf }) => {
        const type = valueOf(schemaPath.type);

        if (type !== 'Transfer' && type !== 'LoanPayment') {
          return null;
        }

        const toAccountId = value();

        if (!toAccountId) {
          return {
            kind: 'toAccountRequired',
            message: 'recurringTransactions.form.validation.toAccountRequired',
          };
        }

        if (toAccountId === valueOf(schemaPath.accountId)) {
          return {
            kind: 'toAccountNotSameAsFromAccount',
            message: 'recurringTransactions.form.validation.toAccountNotSameAsFromAccount',
          };
        }

        return null;
      });

      validate(schemaPath.principalAmount, ({ value, valueOf }) => {
        if (valueOf(schemaPath.type) !== 'LoanPayment') {
          return null;
        }

        const principalAmount = value();

        if (!principalAmount) {
          return {
            kind: 'principalAmountRequired',
            message: 'recurringTransactions.form.validation.principalAmountRequired',
          };
        }

        if (principalAmount <= 0) {
          return {
            kind: 'principalAmountGreaterThanZero',
            message: 'recurringTransactions.form.validation.principalAmountGreaterThanZero',
          };
        }

        if (principalAmount > valueOf(schemaPath.amount)) {
          return {
            kind: 'principalAmountTooLarge',
            message: 'recurringTransactions.form.validation.principalAmountTooLarge',
          };
        }

        return null;
      });

      validate(schemaPath.interval, ({ value }) => {
        const interval = value();

        if (!interval) {
          return {
            kind: 'intervalRequired',
            message: 'recurringTransactions.form.validation.intervalRequired',
          };
        }

        if (interval < 1 || !Number.isInteger(interval)) {
          return {
            kind: 'intervalMinimum',
            message: 'recurringTransactions.form.validation.intervalMinimum',
          };
        }

        return null;
      });

      validate(schemaPath.startDate, ({ value }) =>
        value()
          ? null
          : {
              kind: 'startDateRequired',
              message: 'recurringTransactions.form.validation.startDateRequired',
            },
      );

      validate(schemaPath.endDate, ({ value, valueOf }) => {
        const endDate = value();

        if (!endDate) {
          return null;
        }

        const startDate = valueOf(schemaPath.startDate);

        if (startDate && endDate < startDate) {
          return {
            kind: 'endDateBeforeStart',
            message: 'recurringTransactions.form.validation.endDateBeforeStart',
          };
        }

        return null;
      });
    },
    {
      submission: {
        action: async (field) => {
          this.errorMessage.set('');

          try {
            const value = field().value();
            const paired = value.type === 'Transfer' || value.type === 'LoanPayment';
            const command: SaveRecurringTransactionCommand = {
              type: value.type,
              description: value.description.trim(),
              amount: value.amount,
              principalAmount: value.type === 'LoanPayment' ? value.principalAmount : null,
              accountId: value.accountId,
              toAccountId: paired ? value.toAccountId || null : null,
              categoryId: this.showCategory() ? value.categoryId || null : null,
              frequency: value.frequency,
              interval: value.interval,
              startDate: value.startDate,
              endDate: value.endDate || null,
            };

            const existing = this.data?.recurring;

            if (existing) {
              await firstValueFrom(
                this.recurringService.updateRecurringTransaction(existing.id, {
                  ...command,
                  version: existing.version,
                }),
              );
            } else {
              await firstValueFrom(this.recurringService.createRecurringTransaction(command));
            }

            this.toastService.success(
              this.translocoService.translate('recurringTransactions.saved'),
            );
            this.dialogRef.close(true);
          } catch (err: HttpErrorResponse | any) {
            const errorCode = (err as { error?: { errorCode?: string } })?.error?.errorCode;
            this.errorMessage.set(errorCode ? errorCode : 'recurringTransactions.form.serverError');
          }
        },
      },
    },
  );

  protected readonly selectedType = computed(() => this.recurringForm.type().value());

  protected readonly showSingleAccount = computed(
    () => this.selectedType() === 'Income' || this.selectedType() === 'Expense',
  );

  protected readonly showPairedAccounts = computed(
    () => this.selectedType() === 'Transfer' || this.selectedType() === 'LoanPayment',
  );

  protected readonly showPrincipalAmount = computed(() => this.selectedType() === 'LoanPayment');

  protected readonly categoryType = computed<'Income' | 'Expense'>(() =>
    this.selectedType() === 'Income' ? 'Income' : 'Expense',
  );

  private readonly accounts = computed(() => this.data?.accounts ?? []);

  protected readonly categories = computed(() => this.data?.categories ?? []);

  private readonly destinationAccount = computed(() =>
    this.accounts().find((account) => account.id === this.recurringForm.toAccountId().value()),
  );

  protected readonly showCategory = computed(() => {
    const type = this.selectedType();

    if (type === 'Transfer') {
      return false;
    }

    return !(type === 'LoanPayment' && this.destinationAccount()?.type === 'CreditCard');
  });

  protected readonly accountOptions = computed<SearchableSelectOption[]>(() => {
    const selectedId = this.recurringForm.accountId().value();
    const type = this.selectedType();
    const canUse =
      type === 'Transfer'
        ? Account.canBeUsedForTransfer
        : type === 'LoanPayment'
          ? Account.canBeUsedForFromLoanPayment
          : Account.canBeUsedForIncomeOrExpense;

    return this.accounts()
      .filter((account) => (canUse(account) && !account.isDeleted) || account.id === selectedId)
      .map((account) => ({ value: account.id, label: account.name }));
  });

  protected readonly toAccountOptions = computed<SearchableSelectOption[]>(() => {
    const selectedId = this.recurringForm.toAccountId().value();
    const type = this.selectedType();
    const canUse =
      type === 'LoanPayment' ? Account.canBeUsedForToLoanPayment : Account.canBeUsedForTransfer;

    return this.accounts()
      .filter((account) => (canUse(account) && !account.isDeleted) || account.id === selectedId)
      .map((account) => ({ value: account.id, label: account.name }));
  });

  constructor() {
    effect(() => {
      const categoryId = this.recurringForm.categoryId().value();

      if (!categoryId) {
        return;
      }

      const category = this.categories().find((candidate) => candidate.id === categoryId);

      if (!this.showCategory() || (category && category.type !== this.categoryType())) {
        this.recurringForm.categoryId().value.set('');
      }
    });
  }

  ngOnInit(): void {
    const recurring = this.data?.recurring;

    if (!recurring) {
      return;
    }

    this.recurring.set({
      type: recurring.type,
      description: recurring.description,
      amount: recurring.amount,
      principalAmount: recurring.principalAmount ?? 0,
      accountId: recurring.accountId,
      toAccountId: recurring.toAccountId ?? '',
      categoryId: recurring.categoryId ?? '',
      frequency: recurring.frequency,
      interval: recurring.interval,
      startDate: recurring.startDate,
      endDate: recurring.endDate ?? '',
      version: recurring.version,
    });
  }

  close(): void {
    this.dialogRef.close();
  }
}

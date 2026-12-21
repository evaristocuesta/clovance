import { Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslocoModule, TranslocoService } from '@jsverse/transloco';
import { AccountCard } from '../account-card/account-card';
import { AccountService } from '../services/account.service';
import { Icon } from '@shared/ui/icon/icon';
import { DialogRef } from '@angular/cdk/dialog';
import { AccountForm } from '../account-form/account-form';
import { filter, map, of, startWith, switchMap, take, tap } from 'rxjs';
import { Account } from '../models/account.model';
import { AccountTotals } from '../models/account-totals.model';
import { ConfirmDialog } from '@shared/ui/confirm-dialog/confirm-dialog';
import { DialogService } from '@shared/ui/dialog/dialog.service';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import type { SearchableSelectOption } from '@shared/ui/searchable-select/searchable-select';
import {
  CURRENCY_STORAGE_KEY,
  formatCurrency,
  getCurrencySymbol,
} from '@shared/utils/currency-utils';

@Component({
  selector: 'app-accounts-list',
  imports: [TranslocoModule, AccountCard, Icon, SearchableSelect],
  templateUrl: './accounts-list.html',
  styleUrl: './accounts-list.css',
})
export class AccountsList {
  private readonly accountService = inject(AccountService);
  readonly translocoService = inject(TranslocoService);
  private readonly dialogService = inject(DialogService);
  private readonly refreshTick = signal(0);
  private readonly currency = signal(this.getStoredCurrency());

  readonly currencies = toSignal(this.accountService.getCurrencies(), { initialValue: [] });
  readonly language = toSignal(this.translocoService.langChanges$, {
    initialValue: this.translocoService.getActiveLang(),
  });

  readonly currencySymbolMap = computed(() =>
    Object.fromEntries(this.currencies().map((c) => [c.code.toUpperCase(), c.symbol])),
  );

  protected readonly accounts = toSignal(
    toObservable(this.refreshTick).pipe(
      switchMap(() =>
        this.accountService
          .getAccounts()
          .pipe(
            map((accounts) =>
              [...accounts].sort((a, b) =>
                a.isDeleted === b.isDeleted ? a.name.localeCompare(b.name) : a.isDeleted ? 1 : -1,
              ),
            ),
          ),
      ),
      startWith(null as Account[] | null),
    ),
  );

  protected readonly availableCurrencies = computed(() => {
    const accountCurrencies = new Set(
      (this.accounts() ?? [])
        .filter((account) => !account.isDeleted)
        .map((account) => account.currency.toUpperCase()),
    );
    const catalogCurrencies = this.currencies()
      .map((currency) => currency.code.toUpperCase())
      .filter((currency) => accountCurrencies.has(currency));
    const otherCurrencies = Array.from(accountCurrencies).filter(
      (currency) => !catalogCurrencies.includes(currency),
    );

    return [...catalogCurrencies, ...otherCurrencies];
  });

  protected readonly currencySymbol = (code: string): string =>
    getCurrencySymbol(code, this.currencies());

  protected readonly currencyOptions = computed<SearchableSelectOption[]>(() =>
    this.availableCurrencies().map((code) => ({
      value: code,
      label: `${code} (${this.currencySymbol(code)})`,
    })),
  );

  protected readonly showCurrencySelector = computed(() => this.availableCurrencies().length > 1);

  protected readonly selectedCurrency = computed(() => {
    const available = this.availableCurrencies();
    const current = this.currency();

    return available.includes(current) ? current : (available[0] ?? current);
  });

  private readonly totalsState = computed(() => ({
    accounts: this.accounts(),
    currency: this.selectedCurrency(),
  }));

  protected readonly totals = toSignal<AccountTotals | null>(
    toObservable(this.totalsState).pipe(
      switchMap(({ accounts, currency }) =>
        !accounts?.length
          ? of<AccountTotals>({ currency, netWorth: 0, assets: 0, liabilities: 0 })
          : this.accountService.getAccountTotals(currency),
      ),
    ),
    { initialValue: null },
  );

  protected readonly netWorthClass = computed(() =>
    (this.totals()?.netWorth ?? 0) < 0
      ? 'text-red-600 dark:text-red-400'
      : 'text-primary-700 dark:text-primary-400',
  );

  protected readonly assets = computed(() =>
    this.sortByBalance(
      (this.accounts() ?? []).filter((account) => !account.isDeleted && Account.isAsset(account)),
    ),
  );

  protected readonly liabilities = computed(() =>
    this.sortByBalance(
      (this.accounts() ?? []).filter(
        (account) => !account.isDeleted && Account.isLiability(account),
      ),
    ),
  );

  protected readonly archivedAccounts = computed(() =>
    (this.accounts() ?? [])
      .filter((account) => account.isDeleted)
      .sort((left, right) => left.name.localeCompare(right.name)),
  );

  protected formatAmount(value: number): string {
    return formatCurrency(
      value,
      this.selectedCurrency(),
      this.currencySymbolMap(),
      this.language(),
    );
  }

  protected formatLiabilityAmount(value: number): string {
    return this.formatAmount(Math.abs(value));
  }

  protected onCurrencyChange(value: string): void {
    const currency = value.toUpperCase();
    this.currency.set(currency);
    globalThis.localStorage?.setItem(CURRENCY_STORAGE_KEY, currency);
  }

  private getStoredCurrency(): string {
    return globalThis.localStorage?.getItem(CURRENCY_STORAGE_KEY)?.toUpperCase() || 'EUR';
  }

  private sortByBalance(accounts: Account[]): Account[] {
    return [...accounts].sort(
      (left, right) =>
        Math.abs(right.balance ?? 0) - Math.abs(left.balance ?? 0) ||
        left.name.localeCompare(right.name),
    );
  }

  private refreshAccounts(): void {
    this.refreshTick.update((value) => value + 1);
  }

  private refreshOnDialogSuccess(dialogRef: DialogRef<boolean>): void {
    dialogRef.closed
      .pipe(
        take(1),
        filter((result): result is true => result === true),
        tap(() => this.refreshAccounts()),
      )
      .subscribe();
  }

  protected onEdit(accountId: string): void {
    const dialogRef = this.dialogService.open<boolean>(AccountForm, {
      height: 'auto',
      data: { id: accountId },
    });

    this.refreshOnDialogSuccess(dialogRef);
  }

  protected onDelete(accountId: string): void {
    const name = this.accounts()?.find((account) => account.id === accountId)?.name || '';

    const dialogRef = this.dialogService.open(ConfirmDialog, {
      height: 'auto',
      data: {
        title: this.translocoService.translate('accounts.confirmDeleteTitle'),
        message: this.translocoService.translate('accounts.confirmDeleteMessage', { name }),
        confirmText: this.translocoService.translate('accounts.delete'),
        confirmIcon: 'trash-bin',
        cancelText: this.translocoService.translate('accounts.cancel'),
        danger: true,
      },
    });

    dialogRef.closed.subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }

      this.accountService.deleteAccount(accountId).subscribe({
        next: () => {
          this.refreshAccounts();
        },
        error: (error) => {
          console.error('Error deleting account:', error);
        },
      });
    });
  }

  protected onRestore(accountId: string): void {
    const name = this.accounts()?.find((account) => account.id === accountId)?.name || '';

    const dialogRef = this.dialogService.open(ConfirmDialog, {
      height: 'auto',
      data: {
        title: this.translocoService.translate('accounts.confirmRestoreTitle'),
        message: this.translocoService.translate('accounts.confirmRestoreMessage', { name }),
        confirmText: this.translocoService.translate('accounts.restore'),
        confirmIcon: 'plus',
        cancelText: this.translocoService.translate('accounts.cancel'),
        danger: false,
      },
    });

    dialogRef.closed.subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }

      this.accountService.restoreAccount(accountId).subscribe({
        next: () => {
          this.refreshAccounts();
        },
        error: (error) => {
          console.error('Error restoring account:', error);
        },
      });
    });
  }

  protected onAdd(): void {
    const dialogRef = this.dialogService.open<boolean>(AccountForm, {
      height: 'auto',
    });

    this.refreshOnDialogSuccess(dialogRef);
  }
}

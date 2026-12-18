import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Account } from '../models/account.model';
import { TranslocoDirective } from '@jsverse/transloco';
import { Icon } from '@shared/ui/icon/icon';
import { formatCurrency } from '@shared/utils/currency-utils';

@Component({
  selector: 'app-account-card',
  imports: [TranslocoDirective, Icon, RouterLink],
  templateUrl: './account-card.html',
  styleUrl: './account-card.css',
})
export class AccountCard {
  readonly account = input.required<Account>();
  readonly currencySymbolMap = input.required<Record<string, string>>();
  readonly language = input('en');
  readonly editAccount = output<string>();
  readonly deleteAccount = output<string>();
  readonly restoreAccount = output<string>();

  protected iconName = computed(() => {
    switch (this.account().type) {
      case 'Checking':
        return 'checking';
      case 'Savings':
        return 'savings';
      case 'Cash':
        return 'cash';
      case 'CreditCard':
        return 'credit-card';
      case 'Loan':
        return 'loan';
      case 'Mortgage':
        return 'mortgage';
      case 'Investment':
        return 'investment';
      default:
        return 'checking';
    }
  });
  protected currencyLabel = computed(() =>
    this.currencySymbolMap()[this.account().currency.toUpperCase()]
      ? `${this.account().currency.toUpperCase()} (${this.currencySymbolMap()[this.account().currency.toUpperCase()]})`
      : this.account().currency.toUpperCase(),
  );
  protected typeLabelKey = computed(() =>
    this.account().type ? `accounts.types.${this.account().type}` : null,
  );
  protected formattedBalance = computed(() =>
    formatCurrency(
      this.account().balance ?? 0,
      this.account().currency,
      this.currencySymbolMap(),
      this.language(),
    ),
  );
  protected balanceClass = computed(() =>
    (this.account().balance ?? 0) < 0
      ? 'text-red-600 dark:text-red-400'
      : 'text-primary-700 dark:text-primary-400',
  );

  protected onEdit(): void {
    this.editAccount.emit(this.account().id);
  }

  protected onDelete(): void {
    this.deleteAccount.emit(this.account().id);
  }

  protected onRestore(): void {
    this.restoreAccount.emit(this.account().id);
  }
}

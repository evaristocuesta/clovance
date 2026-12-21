import { Component, computed, inject, input, OnInit, output } from '@angular/core';
import { Account } from '@features/accounts/models/account.model';
import { TranslocoDirective } from '@jsverse/transloco';
import { TransactionFilters } from '../services/transaction.service';
import { form, FormField, FormRoot, maxLength, validate } from '@angular/forms/signals';
import { signal } from '@angular/core';
import { Icon } from '@shared/ui/icon/icon';
import { catchError, of } from 'rxjs';
import { Category } from '@features/categories/models/category.model';
import { CategoryService } from '@features/categories/services/category.service';
import { toSignal } from '@angular/core/rxjs-interop';
import { DescriptionAutocomplete } from '../description-autocomplete/description-autocomplete';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import type {
  SearchableSelectGroup,
  SearchableSelectOption,
} from '@shared/ui/searchable-select/searchable-select';

interface TransactionFiltersFormValue {
  dateFrom: string;
  dateTo: string;
  accountId: string;
  description: string;
  categoryId: string;
  includeSubcategories: boolean;
}

interface CategoryFilterGroup {
  root: Category;
  children: Category[];
}

@Component({
  selector: 'app-transactions-filter',
  imports: [
    TranslocoDirective,
    FormField,
    FormRoot,
    Icon,
    DescriptionAutocomplete,
    SearchableSelect,
  ],
  templateUrl: './transactions-filter.html',
  styleUrl: './transactions-filter.css',
})
export class TransactionsFilter implements OnInit {
  readonly accounts = input<Account[]>([]);
  readonly initialAccountId = input<string | null>(null);
  readonly applyFilters = output<TransactionFilters>();

  private readonly categoryService = inject(CategoryService);
  private readonly categories = toSignal(
    this.categoryService.getCategories().pipe(catchError(() => of([]))),
    { initialValue: [] },
  );

  protected readonly categoryGroups = computed<CategoryFilterGroup[]>(() => {
    const roots = this.categories()
      .filter((category) => category.parentId === null)
      .sort(compareFilterCategories);

    return roots.map((root) => ({
      root,
      children: this.categories()
        .filter((category) => category.parentId === root.id)
        .sort(compareFilterCategories),
    }));
  });

  protected readonly accountOptions = computed<SearchableSelectOption[]>(() =>
    this.accounts().map((account) => ({ value: account.id, label: account.name })),
  );

  protected readonly categorySelectGroups = computed<SearchableSelectGroup[]>(() =>
    this.categoryGroups().map((group) => ({
      label: group.root.name,
      hideLabel: true,
      options: [
        {
          value: group.root.id,
          label: group.root.name,
          depth: 0,
          uppercase: true,
        },
        ...group.children.map((child) => ({
          value: child.id,
          label: child.name,
          depth: 1,
          uppercase: false,
        })),
      ],
    })),
  );

  private readonly filterState = signal<TransactionFiltersFormValue>({
    dateFrom: '',
    dateTo: '',
    accountId: '',
    description: '',
    categoryId: '',
    includeSubcategories: false,
  });

  ngOnInit(): void {
    const accountId = this.initialAccountId();

    if (accountId) {
      this.filterForm.accountId().value.set(accountId);
    }
  }

  protected readonly filterForm = form(
    this.filterState,
    (schemaPath) => {
      validate(schemaPath.dateFrom, ({ value, valueOf }) => {
        const dateFrom = value();
        const dateTo = valueOf(schemaPath.dateTo);

        if ((dateFrom && !dateTo) || (!dateFrom && dateTo)) {
          return {
            kind: 'dateToAndDateFromRequired',
            message: 'transactions.filters.dateToAndDateFromRequired',
          };
        }

        if (dateFrom && dateTo && new Date(dateFrom) > new Date(dateTo)) {
          return {
            kind: 'invalidDateRange',
            message: 'transactions.filters.invalidDateRange',
          };
        }

        return null;
      });

      validate(schemaPath.dateTo, ({ value, valueOf }) => {
        const dateTo = value();
        const dateFrom = valueOf(schemaPath.dateFrom);

        if ((dateFrom && !dateTo) || (!dateFrom && dateTo)) {
          return {
            kind: 'dateToAndDateFromRequired',
            message: 'transactions.filters.dateToAndDateFromRequired',
          };
        }

        if (dateFrom && dateTo && new Date(dateFrom) > new Date(dateTo)) {
          return {
            kind: 'invalidDateRange',
            message: 'transactions.filters.invalidDateRange',
          };
        }

        return null;
      });

      maxLength(schemaPath.description, 250, {
        message: 'transactions.filters.descriptionMaxLength',
      });
    },
    {
      submission: {
        action: async (field) => {
          const formValue = field().value();

          this.applyFilters.emit({
            dateFrom: formValue.dateFrom || null,
            dateTo: formValue.dateTo || null,
            accountId: formValue.accountId || null,
            description: formValue.description.trim() || null,
            categoryId: formValue.categoryId || null,
            includeSubcategories: formValue.includeSubcategories,
          });
        },
      },
    },
  );

  protected getDateRangeErrorMessage(): string | null {
    const dateFromError = this.filterForm.dateFrom().errors()[0]?.message;
    if (dateFromError) {
      return dateFromError;
    }

    const dateToError = this.filterForm.dateTo().errors()[0]?.message;
    return dateToError ?? null;
  }

  protected getDescriptionErrorMessage(): string | null {
    return this.filterForm.description().errors()[0]?.message ?? null;
  }

  onReset(): void {
    this.filterState.set({
      dateFrom: '',
      dateTo: '',
      accountId: '',
      description: '',
      categoryId: '',
      includeSubcategories: false,
    });

    this.applyFilters.emit({
      dateFrom: null,
      dateTo: null,
      accountId: null,
      description: null,
      categoryId: null,
      includeSubcategories: false,
    });
  }
}

function compareFilterCategories(left: Category, right: Category): number {
  const typeOrder = { Expense: 0, Income: 1 } as const;

  return (
    typeOrder[left.type] - typeOrder[right.type] ||
    left.sortOrder - right.sortOrder ||
    left.name.localeCompare(right.name)
  );
}

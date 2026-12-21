import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { FormValueControl } from '@angular/forms/signals';
import { TranslocoDirective } from '@jsverse/transloco';
import { Transaction } from '../models/transaction.model';
import {
  DescriptionSuggestion,
  DescriptionSuggestionType,
  TransactionService,
} from '../services/transaction.service';

const SEARCH_DEBOUNCE_MS = 250;
const MINIMUM_QUERY_LENGTH = 2;

interface HighlightedSuggestion {
  suggestion: DescriptionSuggestion;
  before: string;
  match: string;
  after: string;
}

@Component({
  selector: 'app-description-autocomplete',
  imports: [TranslocoDirective],
  templateUrl: './description-autocomplete.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class DescriptionAutocomplete implements FormValueControl<string> {
  /** Bound to the form field with `[formField]`; the only required part of the contract. */
  readonly value = model.required<string>();
  readonly inputId = input('description');
  readonly placeholderKey = input('transactions.descriptionPlaceholder');
  readonly size = input<'md' | 'sm'>('md');
  /** Current transaction type, so income and expense histories stay separate. */
  readonly type = input<Transaction['type'] | null>(null);
  /** Searches descriptions across every transaction type, for the list filter. */
  readonly searchAllTypes = input(false);
  /** Disables the control while the form is being submitted. */
  readonly submitting = input(false);

  readonly disabled = input(false);
  readonly invalid = input(false);
  readonly touched = input(false);
  /** Marks the field as touched when focus leaves the control. */
  readonly touch = output<void>();
  /** Emits the chosen suggestion so the form can reuse its last category. */
  readonly suggestionSelected = output<DescriptionSuggestion>();

  private readonly transactionService = inject(TransactionService);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly suggestions = signal<DescriptionSuggestion[]>([]);
  protected readonly isOpen = signal(false);
  protected readonly activeIndex = signal(-1);
  protected readonly isDisabled = computed(() => this.disabled() || this.submitting());
  protected readonly optionsId = computed(() => `${this.inputId()}-suggestions`);
  protected readonly highlighted = computed<HighlightedSuggestion[]>(() =>
    this.suggestions().map((suggestion) => ({
      suggestion,
      ...this.splitMatch(suggestion.description),
    })),
  );
  protected readonly inputClasses = computed(() => {
    const border =
      this.invalid() && this.touched()
        ? 'border-red-500 dark:border-red-500'
        : 'border-gray-300 dark:border-gray-600';
    const sizing =
      this.size() === 'sm'
        ? 'bg-white px-3 py-2 text-sm dark:bg-gray-700'
        : 'bg-gray-50 p-2.5 dark:bg-gray-700';

    return [
      'block w-full rounded-lg border text-gray-900 placeholder:text-gray-400',
      'focus:border-primary-600 focus:ring-primary-600 dark:text-white',
      'dark:focus:border-primary-500 dark:focus:ring-primary-500',
      'disabled:cursor-not-allowed disabled:opacity-60',
      sizing,
      border,
    ].join(' ');
  });

  private readonly searchType = computed<DescriptionSuggestionType | null>(() => {
    if (this.searchAllTypes()) {
      return null;
    }

    const type = this.type();
    return type === 'Income' || type === 'Expense' || type === 'Transfer' || type === 'LoanPayment'
      ? type
      : null;
  });

  private debounceTimer: ReturnType<typeof setTimeout> | undefined;
  private requestSequence = 0;
  private selectedDescription: string | null = null;

  constructor() {
    this.destroyRef.onDestroy(() => this.clearDebounce());

    // Suggestions belong to the type they were searched for, so a type change closes them
    // instead of leaving income suggestions in an expense form.
    effect(() => {
      this.type();
      this.close();
    });
  }

  protected onInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.value.set(input.value);
    this.selectedDescription = null;
    this.scheduleSearch(input.value);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const suggestions = this.suggestions();

    if (event.key === 'ArrowDown' && suggestions.length > 0) {
      event.preventDefault();

      if (!this.isOpen()) {
        this.isOpen.set(true);
        this.activeIndex.set(0);
        return;
      }

      this.activeIndex.update((index) => (index + 1) % suggestions.length);
      return;
    }

    if (event.key === 'ArrowUp' && suggestions.length > 0) {
      event.preventDefault();

      if (!this.isOpen()) {
        this.isOpen.set(true);
        this.activeIndex.set(suggestions.length - 1);
        return;
      }

      this.activeIndex.update((index) => (index - 1 + suggestions.length) % suggestions.length);
      return;
    }

    if (event.key === 'Enter' && this.isOpen()) {
      const suggestion = suggestions[this.activeIndex()];

      if (suggestion) {
        event.preventDefault();
        this.select(suggestion);
      }
      return;
    }

    if (event.key === 'Escape' && this.isOpen()) {
      event.preventDefault();
      this.close();
      return;
    }

    if (event.key === 'Tab') {
      this.close();
    }
  }

  protected select(suggestion: DescriptionSuggestion): void {
    this.selectedDescription = suggestion.description;
    this.value.set(suggestion.description);
    this.close();
    this.suggestionSelected.emit(suggestion);
  }

  /**
   * Keeps focus in the input while an option is clicked; otherwise the blur closes the
   * panel before the click handler runs and the option can never be selected with a mouse.
   */
  protected onOptionMouseDown(event: MouseEvent): void {
    event.preventDefault();
  }

  protected onFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;

    if (!next || !this.elementRef.nativeElement.contains(next)) {
      this.close();
      this.touch.emit();
    }
  }

  protected onDocumentClick(event: MouseEvent): void {
    if (!this.elementRef.nativeElement.contains(event.target as Node)) {
      this.close();
    }
  }

  private scheduleSearch(rawQuery: string): void {
    this.clearDebounce();

    const query = rawQuery.trim();
    const type = this.searchType();

    // Opening balances get no suggestions: their description is personal and is not part
    // of the reusable history. Transfer and loan payment forms do have their own history.
    // The list filter opts into searching every type.
    if (
      query.length < MINIMUM_QUERY_LENGTH ||
      (!this.searchAllTypes() && type === null) ||
      this.selectedDescription === rawQuery
    ) {
      this.close();
      return;
    }

    const sequence = ++this.requestSequence;

    this.debounceTimer = setTimeout(() => {
      this.transactionService
        .getDescriptionSuggestions(query, type, 8, this.searchAllTypes())
        .subscribe({
          next: (suggestions) => {
            // A slower response must not overwrite the results of a newer query.
            if (sequence !== this.requestSequence) {
              return;
            }

            this.suggestions.set(suggestions);
            this.activeIndex.set(suggestions.length > 0 ? 0 : -1);
            this.isOpen.set(suggestions.length > 0);
          },
          error: () => {
            if (sequence === this.requestSequence) {
              this.close();
            }
          },
        });
    }, SEARCH_DEBOUNCE_MS);
  }

  private close(): void {
    // Cancel a pending search and invalidate in-flight responses: otherwise a request
    // started before the panel closed could reopen it with results for stale text.
    this.clearDebounce();
    this.requestSequence++;
    this.isOpen.set(false);
    this.activeIndex.set(-1);
  }

  private clearDebounce(): void {
    if (this.debounceTimer !== undefined) {
      clearTimeout(this.debounceTimer);
      this.debounceTimer = undefined;
    }
  }

  protected optionId(index: number): string {
    return `${this.inputId()}-suggestion-${index}`;
  }

  private splitMatch(description: string): { before: string; match: string; after: string } {
    const query = (this.value() ?? '').trim();
    const index =
      query.length >= MINIMUM_QUERY_LENGTH
        ? this.normalizeForMatch(description).indexOf(this.normalizeForMatch(query))
        : -1;

    if (index < 0) {
      return { before: description, match: '', after: '' };
    }

    return {
      before: description.slice(0, index),
      match: description.slice(index, index + query.length),
      after: description.slice(index + query.length),
    };
  }

  /** Folds case and accents like the API search, so "cafe" highlights "Café". */
  private normalizeForMatch(value: string): string {
    return value
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .toLowerCase();
  }
}

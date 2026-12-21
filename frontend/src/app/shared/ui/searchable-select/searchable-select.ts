import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { OverlayModule } from '@angular/cdk/overlay';
import type { ConnectedPosition } from '@angular/cdk/overlay';
import { FormValueControl } from '@angular/forms/signals';
import { TranslocoService } from '@jsverse/transloco';
import { filter } from 'rxjs';
import { Icon } from '@shared/ui/icon/icon';
import { createCollator, normalizeForSearch } from '@shared/utils/text-utils';

export interface SearchableSelectOption {
  value: string;
  /** Already translated or user-provided text. Used when `labelKey` is absent. */
  label?: string;
  /** Translation key resolved reactively with the active language. */
  labelKey?: string;
  /** Visual indentation level for hierarchical options. */
  depth?: number;
  /** Renders the option in uppercase, used for selectable parent categories. */
  uppercase?: boolean;
}

export interface SearchableSelectGroup {
  label?: string;
  labelKey?: string;
  /** Keeps the group label for searching without rendering it as a heading. */
  hideLabel?: boolean;
  options: readonly SearchableSelectOption[];
}

export type SearchableSelectSortMode = 'alphabetical' | 'preserve';

export type SearchableSelectSize = 'xs' | 'sm' | 'md';

interface ResolvedOption {
  value: string;
  label: string;
  depth: number;
  uppercase: boolean;
}

interface ResolvedGroup {
  label: string;
  hideLabel: boolean;
  options: ResolvedOption[];
}

interface VisibleOption extends ResolvedOption {
  index: number;
}

interface VisibleSection {
  label: string | null;
  hideLabel: boolean;
  options: VisibleOption[];
}

let nextSearchableSelectId = 0;

@Component({
  selector: 'app-searchable-select',
  imports: [OverlayModule, Icon],
  templateUrl: './searchable-select.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
  },
})
export class SearchableSelect implements FormValueControl<string> {
  /** Bound to the form field with `[formField]` or to a signal with `[value]`. */
  readonly value = model.required<string>();
  readonly controlId = input(`searchable-select-${++nextSearchableSelectId}`);
  readonly options = input<readonly SearchableSelectOption[]>([]);
  readonly groups = input<readonly SearchableSelectGroup[]>([]);
  readonly placeholderKey = input<string | null>(null);
  readonly sortMode = input<SearchableSelectSortMode>('alphabetical');
  readonly size = input<SearchableSelectSize>('md');
  readonly ariaLabel = input<string | null>(null);
  readonly searchPlaceholderKey = input('searchableSelect.searchPlaceholder');
  readonly noResultsKey = input('searchableSelect.noResults');
  readonly searchLabelKey = input('searchableSelect.searchLabel');
  readonly disabled = input(false);
  readonly invalid = input(false);
  readonly touched = input(false);
  readonly touch = output<void>();
  /** Emits only when the user picks an option, not on programmatic value writes. */
  readonly selectionChange = output<string>();

  private readonly translocoService = inject(TranslocoService);
  private readonly elementRef = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly triggerButton = viewChild<ElementRef<HTMLButtonElement>>('triggerButton');

  private readonly activeLanguage = toSignal(this.translocoService.langChanges$, {
    initialValue: this.translocoService.getActiveLang(),
  });
  private readonly translationsVersion = toSignal(
    this.translocoService.events$.pipe(filter((event) => event.type === 'translationLoadSuccess')),
    { initialValue: null },
  );

  protected readonly isOpen = signal(false);
  protected readonly query = signal('');
  protected readonly activeIndex = signal(-1);
  protected readonly triggerWidth = signal(0);

  protected readonly listboxId = computed(() => `${this.controlId()}-listbox`);
  protected readonly searchInputId = computed(() => `${this.controlId()}-search`);

  protected readonly isDisabled = computed(() => this.disabled());

  protected readonly selectedLabel = computed(() => {
    this.activeLanguage();
    const value = this.value();

    if (value === '' && this.hasPlaceholder()) {
      return this.placeholderLabel();
    }

    return this.allOptions().find((option) => option.value === value)?.label ?? '';
  });

  protected readonly triggerClasses = computed(() => {
    const sizeClasses = {
      md: 'p-2.5',
      sm: 'px-2.5 py-1.5 text-sm',
      xs: 'px-2.5 py-1 text-xs',
    }[this.size()];
    const background =
      this.size() === 'md' ? 'bg-gray-50 dark:bg-gray-700' : 'bg-white dark:bg-gray-700';
    const border =
      this.invalid() && this.touched()
        ? 'border-red-500 dark:border-red-500'
        : 'border-gray-300 dark:border-gray-600';

    return [
      'flex w-full items-center justify-between gap-2 rounded-lg border text-left text-gray-900',
      'focus:border-primary-600 focus:outline-none focus:ring-2 focus:ring-primary-600',
      'disabled:cursor-not-allowed disabled:opacity-60 dark:text-white',
      'dark:focus:border-primary-500 dark:focus:ring-primary-500',
      sizeClasses,
      background,
      border,
    ].join(' ');
  });

  protected readonly overlayPositions: ConnectedPosition[] = [
    {
      originX: 'start',
      originY: 'bottom',
      overlayX: 'start',
      overlayY: 'top',
      offsetY: 4,
    },
    {
      originX: 'start',
      originY: 'top',
      overlayX: 'start',
      overlayY: 'bottom',
      offsetY: -4,
    },
  ];

  private readonly hasPlaceholder = computed(
    () => this.placeholderKey() !== null && this.placeholderKey() !== '',
  );

  private readonly placeholderLabel = computed(() => {
    const key = this.placeholderKey();
    return key ? this.translate(key) : '';
  });

  private readonly resolvedOptions = computed<ResolvedOption[]>(() => {
    const language = this.activeLanguage();
    const options = this.options().map((option) => ({
      value: option.value,
      label: this.resolveLabel(option),
      depth: option.depth ?? 0,
      uppercase: option.uppercase ?? false,
    }));

    if (this.sortMode() !== 'alphabetical') {
      return options;
    }

    const collator = createCollator(language);
    return [...options].sort((left, right) => collator.compare(left.label, right.label));
  });

  private readonly resolvedGroups = computed<ResolvedGroup[]>(() => {
    const language = this.activeLanguage();
    const groups = this.groups().map((group) => ({
      label: this.resolveLabel({ label: group.label, labelKey: group.labelKey }),
      hideLabel: group.hideLabel ?? false,
      options: group.options.map((option) => ({
        value: option.value,
        label: this.resolveLabel(option),
        depth: option.depth ?? 0,
        uppercase: option.uppercase ?? false,
      })),
    }));

    if (this.sortMode() !== 'alphabetical') {
      return groups;
    }

    const collator = createCollator(language);
    return groups
      .map((group) => ({
        label: group.label,
        hideLabel: group.hideLabel,
        options: [...group.options].sort((left, right) =>
          collator.compare(left.label, right.label),
        ),
      }))
      .sort((left, right) => collator.compare(left.label, right.label));
  });

  private readonly allOptions = computed<ResolvedOption[]>(() => [
    ...this.resolvedOptions(),
    ...this.resolvedGroups().flatMap((group) => group.options),
  ]);

  private readonly filteredSections = computed<{
    sections: Array<{ label: string | null; hideLabel: boolean; options: ResolvedOption[] }>;
    hasMatches: boolean;
  }>(() => {
    const query = normalizeForSearch(this.query().trim());
    const flatOptions = this.resolvedOptions();
    const groups = this.resolvedGroups();

    if (!query) {
      const sections: Array<{
        label: string | null;
        hideLabel: boolean;
        options: ResolvedOption[];
      }> = [];

      if (flatOptions.length > 0) {
        sections.push({ label: null, hideLabel: false, options: flatOptions });
      }

      for (const group of groups) {
        if (group.options.length > 0) {
          sections.push({
            label: group.label,
            hideLabel: group.hideLabel,
            options: group.options,
          });
        }
      }

      return {
        sections,
        hasMatches: sections.length > 0,
      };
    }

    const matchingFlatOptions = flatOptions.filter((option) =>
      normalizeForSearch(option.label).includes(query),
    );
    const matchingGroups = groups
      .map((group) => {
        const groupMatches = normalizeForSearch(group.label).includes(query);
        const options = groupMatches
          ? group.options
          : group.options.filter((option) => normalizeForSearch(option.label).includes(query));

        return { label: group.label, hideLabel: group.hideLabel, options };
      })
      .filter((group) => group.options.length > 0);

    const sections: Array<{
      label: string | null;
      hideLabel: boolean;
      options: ResolvedOption[];
    }> = [];

    if (matchingFlatOptions.length > 0) {
      sections.push({ label: null, hideLabel: false, options: matchingFlatOptions });
    }

    sections.push(...matchingGroups);

    return {
      sections,
      hasMatches: sections.length > 0,
    };
  });

  protected readonly visibleSections = computed<VisibleSection[]>(() => {
    const sections = this.filteredSections().sections;
    const visible: VisibleSection[] = [];
    let index = 0;

    if (this.hasPlaceholder()) {
      visible.push({
        label: null,
        hideLabel: false,
        options: [
          {
            value: '',
            label: this.placeholderLabel(),
            depth: 0,
            uppercase: false,
            index: index++,
          },
        ],
      });
    }

    for (const section of sections) {
      visible.push({
        label: section.label,
        hideLabel: section.hideLabel,
        options: section.options.map((option) => ({ ...option, index: index++ })),
      });
    }

    return visible;
  });

  protected readonly visibleOptions = computed<VisibleOption[]>(() =>
    this.visibleSections().flatMap((section) => section.options),
  );

  protected readonly noResults = computed(() => !this.filteredSections().hasMatches);
  protected readonly noResultsLabel = computed(() => this.translate(this.noResultsKey()));
  protected readonly searchLabel = computed(() => this.translate(this.searchLabelKey()));
  protected readonly searchPlaceholder = computed(() =>
    this.translate(this.searchPlaceholderKey()),
  );
  protected readonly activeDescendantId = computed(() => {
    const index = this.activeIndex();
    return index >= 0 && index < this.visibleOptions().length ? this.optionId(index) : null;
  });

  constructor() {
    effect(() => {
      if (this.isDisabled()) {
        this.close(false);
      }
    });
  }

  protected toggle(): void {
    if (this.isOpen()) {
      this.close(true);
      return;
    }

    this.open();
  }

  protected onTriggerKeydown(event: KeyboardEvent): void {
    if (this.isDisabled()) {
      return;
    }

    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();

      if (!this.isOpen()) {
        this.open();
      }
    }
  }

  protected onTriggerBlur(): void {
    if (!this.isOpen()) {
      this.touch.emit();
    }
  }

  protected onSearchInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.query.set(text);

    const options = this.visibleOptions();
    const query = normalizeForSearch(text.trim());

    if (!query) {
      const selectedIndex = options.findIndex((option) => option.value === this.value());
      this.activeIndex.set(selectedIndex);
      return;
    }

    const firstMatch = options.findIndex((option) => option.value !== '');
    this.activeIndex.set(firstMatch);
    this.scrollActiveIntoView();
  }

  protected onSearchKeydown(event: KeyboardEvent): void {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.moveActive(1);
        return;
      case 'ArrowUp':
        event.preventDefault();
        this.moveActive(-1);
        return;
      case 'Home':
        event.preventDefault();
        this.setActive(0);
        return;
      case 'End':
        event.preventDefault();
        this.setActive(this.visibleOptions().length - 1);
        return;
      case 'Enter': {
        const option = this.visibleOptions()[this.activeIndex()];
        if (option) {
          event.preventDefault();
          this.select(option);
        }
        return;
      }
      case 'Escape':
        event.preventDefault();
        this.close(true);
        this.focusTrigger();
        return;
      case 'Tab':
        this.close(true);
        this.focusTrigger();
        return;
      default:
        return;
    }
  }

  protected onOptionMouseDown(event: MouseEvent): void {
    // Keep focus in the search box until the click has selected the option.
    event.preventDefault();
  }

  protected onOptionClick(option: VisibleOption): void {
    this.select(option);
  }

  protected onOptionMouseEnter(index: number): void {
    this.activeIndex.set(index);
  }

  protected onOverlayAttach(): void {
    setTimeout(() => {
      if (!this.isOpen()) {
        return;
      }

      document.getElementById(this.searchInputId())?.focus();
    });
  }

  protected onOverlayOutsideClick(event: MouseEvent): void {
    const target = event.target;
    if (target instanceof Node && this.elementRef.nativeElement.contains(target)) {
      return;
    }

    this.close(true);
  }

  protected optionId(index: number): string {
    return `${this.controlId()}-option-${index}`;
  }

  protected optionPaddingLeft(depth: number): number {
    return 12 + Math.max(0, depth) * 16;
  }

  private open(): void {
    if (this.isDisabled()) {
      return;
    }

    this.query.set('');
    this.triggerWidth.set(this.triggerButton()?.nativeElement.getBoundingClientRect().width ?? 0);
    const selectedIndex = this.visibleOptions().findIndex(
      (option) => option.value === this.value(),
    );
    this.activeIndex.set(selectedIndex);
    this.isOpen.set(true);
  }

  private close(markTouched: boolean): void {
    const wasOpen = this.isOpen();

    if (wasOpen) {
      this.isOpen.set(false);
      this.query.set('');
      this.activeIndex.set(-1);
    }

    if (markTouched && (wasOpen || this.touched() === false)) {
      this.touch.emit();
    }
  }

  private select(option: VisibleOption): void {
    this.value.set(option.value);
    this.close(false);
    this.touch.emit();
    this.selectionChange.emit(option.value);
    this.focusTrigger();
  }

  private moveActive(delta: number): void {
    const options = this.visibleOptions();

    if (options.length === 0) {
      return;
    }

    const current = this.activeIndex();
    const next =
      current < 0
        ? delta > 0
          ? 0
          : options.length - 1
        : (current + delta + options.length) % options.length;

    this.setActive(next);
  }

  private setActive(index: number): void {
    const options = this.visibleOptions();

    if (index < 0 || index >= options.length) {
      return;
    }

    this.activeIndex.set(index);
    this.scrollActiveIntoView();
  }

  private scrollActiveIntoView(): void {
    const id = this.activeDescendantId();

    if (!id || typeof document === 'undefined') {
      return;
    }

    const element = document.getElementById(id);

    if (element && typeof element.scrollIntoView === 'function') {
      element.scrollIntoView({ block: 'nearest' });
    }
  }

  private focusTrigger(): void {
    this.triggerButton()?.nativeElement.focus();
  }

  private resolveLabel(option: { label?: string; labelKey?: string }): string {
    if (option.labelKey) {
      return this.translate(option.labelKey);
    }

    return option.label ?? '';
  }

  private translate(key: string): string {
    this.activeLanguage();
    this.translationsVersion();
    return this.translocoService.translate(key);
  }
}

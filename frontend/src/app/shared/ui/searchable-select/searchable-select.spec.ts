import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormField, form } from '@angular/forms/signals';
import { TranslocoService } from '@jsverse/transloco';

import { provideTestTransloco } from '@testing/test-transloco';
import { SearchableSelect } from './searchable-select';
import type {
  SearchableSelectGroup,
  SearchableSelectOption,
  SearchableSelectSortMode,
} from './searchable-select';

@Component({
  selector: 'app-searchable-select-host',
  imports: [SearchableSelect],
  template: `<app-searchable-select
    controlId="combo"
    [value]="value()"
    (valueChange)="value.set($event)"
    (selectionChange)="selectionChanges.set([...selectionChanges(), $event])"
    [options]="options()"
    [groups]="groups()"
    [sortMode]="sortMode()"
    [placeholderKey]="placeholderKey()"
  />`,
})
class Host {
  readonly value = signal('');
  readonly selectionChanges = signal<string[]>([]);
  readonly options = signal<SearchableSelectOption[]>([]);
  readonly groups = signal<SearchableSelectGroup[]>([]);
  readonly sortMode = signal<SearchableSelectSortMode>('alphabetical');
  readonly placeholderKey = signal<string | null>(null);
}

@Component({
  selector: 'app-searchable-select-form-host',
  imports: [SearchableSelect, FormField],
  template: `<app-searchable-select
    controlId="form-combo"
    [formField]="form.value"
    [options]="options"
  />`,
})
class FormHost {
  readonly model = signal({ value: '' });
  readonly form = form(this.model);
  readonly options: SearchableSelectOption[] = [{ value: 'a', label: 'Apple' }];
}

describe('SearchableSelect', () => {
  let fixture: ComponentFixture<Host>;
  let host: Host;

  const trigger = (): HTMLButtonElement =>
    fixture.nativeElement.querySelector('button#combo') as HTMLButtonElement;
  const searchInput = (): HTMLInputElement =>
    document.getElementById('combo-search') as HTMLInputElement;
  const options = (): HTMLElement[] =>
    Array.from(document.querySelectorAll('#combo-listbox [role="option"]')) as HTMLElement[];
  const optionLabels = (): string[] => options().map((option) => option.textContent?.trim() ?? '');

  const open = async (): Promise<void> => {
    trigger().click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const search = (value: string): void => {
    const input = searchInput();
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  const press = (key: string): KeyboardEvent => {
    const event = new KeyboardEvent('keydown', { key, cancelable: true, bubbles: true });
    searchInput().dispatchEvent(event);
    fixture.detectChanges();
    return event;
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Host],
      providers: [provideTestTransloco()],
    }).compileComponents();

    fixture = TestBed.createComponent(Host);
    host = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
  });

  it('sorts flat options alphabetically with accents and natural numbers', async () => {
    host.options.set([
      { value: 'z', label: 'Zebra' },
      { value: 'e', label: 'Éclair' },
      { value: 'a', label: 'apple' },
      { value: 'i10', label: 'Item 10' },
      { value: 'i2', label: 'Item 2' },
    ]);
    fixture.detectChanges();

    await open();

    expect(optionLabels()).toEqual(['apple', 'Éclair', 'Item 2', 'Item 10', 'Zebra']);
  });

  it('preserves group and option order when sortMode is preserve', async () => {
    host.sortMode.set('preserve');
    host.groups.set([
      { label: 'Second', options: [{ value: 'b', label: 'Beta' }] },
      { label: 'First', options: [{ value: 'a', label: 'Alpha' }] },
    ]);
    fixture.detectChanges();

    await open();

    expect(optionLabels()).toEqual(['Beta', 'Alpha']);
    const groupLabels = Array.from(
      document.querySelectorAll('#combo-listbox li[role="presentation"]'),
    ).map((item) => item.textContent?.trim());
    expect(groupLabels).toEqual(['Second', 'First']);
  });

  it('hides group headings while keeping the group label searchable and parent options uppercase', async () => {
    host.sortMode.set('preserve');
    host.groups.set([
      {
        label: 'Everyday',
        hideLabel: true,
        options: [
          { value: 'everyday', label: 'Everyday', depth: 0, uppercase: true },
          { value: 'groceries', label: 'Groceries', depth: 1 },
        ],
      },
    ]);
    fixture.detectChanges();

    await open();

    expect(optionLabels()).toEqual(['Everyday', 'Groceries']);
    expect(document.querySelectorAll('#combo-listbox li[role="presentation"]').length).toBe(0);
    expect(options()[0].classList.contains('uppercase')).toBe(true);
    expect(options()[1].classList.contains('uppercase')).toBe(false);

    search('everyday');
    expect(optionLabels()).toEqual(['Everyday', 'Groceries']);
  });

  it('filters options case- and accent-insensitively', async () => {
    host.options.set([
      { value: 'a', label: 'Apple' },
      { value: 'e', label: 'Éclair' },
      { value: 'z', label: 'Zebra' },
    ]);
    fixture.detectChanges();

    await open();
    search('eclair');
    expect(optionLabels()).toEqual(['Éclair']);

    search('APP');
    expect(optionLabels()).toEqual(['Apple']);

    search('zzz');
    expect(optionLabels()).toEqual([]);
    expect(document.getElementById('combo-listbox')?.textContent).toContain('No results found');
  });

  it('matches children by their group name', async () => {
    host.sortMode.set('preserve');
    host.groups.set([
      {
        label: 'Everyday',
        options: [
          { value: 'everyday', label: 'Everyday' },
          { value: 'groceries', label: 'Groceries' },
        ],
      },
      {
        label: 'Home',
        options: [
          { value: 'home', label: 'Home' },
          { value: 'rent', label: 'Rent' },
        ],
      },
    ]);
    fixture.detectChanges();

    await open();
    search('gro');
    expect(optionLabels()).toEqual(['Groceries']);

    search('home');
    expect(optionLabels()).toEqual(['Home', 'Rent']);
  });

  it('keeps the placeholder option pinned at the top and out of search filtering', async () => {
    host.placeholderKey.set('transactions.uncategorized');
    host.options.set([
      { value: 'z', label: 'Zebra' },
      { value: 'a', label: 'Apple' },
    ]);
    fixture.detectChanges();

    await open();
    expect(optionLabels()).toEqual(['Uncategorized', 'Apple', 'Zebra']);

    search('apple');
    expect(optionLabels()).toEqual(['Uncategorized', 'Apple']);
  });

  it('indents options according to their depth', async () => {
    host.sortMode.set('preserve');
    host.options.set([
      { value: 'parent', label: 'Parent', depth: 0 },
      { value: 'child', label: 'Child', depth: 1 },
    ]);
    fixture.detectChanges();

    await open();

    const [parent, child] = options();
    expect(parent.style.paddingLeft).toBe('12px');
    expect(child.style.paddingLeft).toBe('28px');
  });

  it('keeps the full selected label visible next to the check icon', async () => {
    host.value.set('usd');
    host.options.set([{ value: 'usd', label: 'USD ($)' }]);
    fixture.detectChanges();

    await open();

    const option = options()[0];
    const label = option.querySelector('span');

    expect(label?.textContent?.trim()).toBe('USD ($)');
    expect(label?.classList.contains('break-words')).toBe(true);
    expect(option.querySelector('app-icon')).not.toBeNull();
  });

  it('selects with the keyboard, emits user changes and returns focus to the trigger', async () => {
    host.options.set([
      { value: 'a', label: 'Apple' },
      { value: 'z', label: 'Zebra' },
    ]);
    fixture.detectChanges();

    await open();
    press('ArrowDown');
    const enter = press('Enter');

    expect(enter.defaultPrevented).toBe(true);
    expect(host.value()).toBe('a');
    expect(host.selectionChanges()).toEqual(['a']);
    expect(document.getElementById('combo-listbox')).toBeNull();
    expect(document.activeElement).toBe(trigger());
  });

  it('closes with Escape and returns focus to the trigger without changing the value', async () => {
    host.value.set('z');
    host.options.set([
      { value: 'a', label: 'Apple' },
      { value: 'z', label: 'Zebra' },
    ]);
    fixture.detectChanges();

    await open();
    const escape = press('Escape');

    expect(escape.defaultPrevented).toBe(true);
    expect(host.value()).toBe('z');
    expect(host.selectionChanges()).toEqual([]);
    expect(document.getElementById('combo-listbox')).toBeNull();
    expect(document.activeElement).toBe(trigger());
  });

  it('re-sorts translated options when the active language changes', async () => {
    const transloco = TestBed.inject(TranslocoService);

    host.options.set([
      { value: 'income', labelKey: 'transactions.titleIncome' },
      { value: 'expense', labelKey: 'transactions.titleExpense' },
    ]);
    fixture.detectChanges();

    await open();
    const englishOrder = optionLabels();
    expect(englishOrder).toEqual(['Expense', 'Income']);

    transloco.setActiveLang('es');
    fixture.detectChanges();

    expect(optionLabels()).not.toEqual(englishOrder);
  });
});

describe('SearchableSelect form field integration', () => {
  it('writes selections into the form value and marks the field touched', async () => {
    await TestBed.configureTestingModule({
      imports: [FormHost],
      providers: [provideTestTransloco()],
    }).compileComponents();

    const fixture = TestBed.createComponent(FormHost);
    const formHost = fixture.componentInstance;
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('button#form-combo') as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();

    const option = document.querySelector(
      '#form-combo-listbox [role="option"]',
    ) as HTMLElement | null;
    option?.click();
    fixture.detectChanges();

    expect(formHost.model().value).toBe('a');
    expect(formHost.form.value().touched()).toBe(true);
    fixture.destroy();
  });
});

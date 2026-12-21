import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { form, FormField } from '@angular/forms/signals';
import { of } from 'rxjs';

import { DescriptionSuggestion, TransactionService } from '../services/transaction.service';
import { Transaction } from '../models/transaction.model';
import { DescriptionAutocomplete } from './description-autocomplete';

@Component({
  selector: 'app-description-autocomplete-host',
  imports: [DescriptionAutocomplete, FormField],
  template: `<app-description-autocomplete
    [formField]="form.description"
    [inputId]="inputId()"
    [searchAllTypes]="searchAllTypes()"
    [type]="type()"
    [submitting]="submitting()"
  />`,
})
class Host {
  readonly model = signal({ description: '' });
  readonly form = form(this.model);
  readonly inputId = signal('description');
  readonly searchAllTypes = signal(false);
  readonly type = signal<Transaction['type']>('Expense');
  readonly submitting = signal(false);
}

const suggestions: DescriptionSuggestion[] = [
  {
    description: 'Mercadona',
    lastUsed: '2026-12-01',
    usageCount: 14,
    categoryId: null,
    categoryName: null,
    categoryColor: null,
  },
  {
    description: 'Mercado',
    lastUsed: '2026-11-20',
    usageCount: 3,
    categoryId: null,
    categoryName: null,
    categoryColor: null,
  },
];

describe('DescriptionAutocomplete', () => {
  let fixture: ComponentFixture<Host>;
  let host: Host;
  let getDescriptionSuggestions: ReturnType<typeof vi.fn>;

  const input = (): HTMLInputElement =>
    fixture.nativeElement.querySelector('#description') as HTMLInputElement;

  const options = (): HTMLElement[] =>
    Array.from(fixture.nativeElement.querySelectorAll('[role="option"]')) as HTMLElement[];

  const type = (value: string): void => {
    input().value = value;
    input().dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  const advance = (milliseconds: number): void => {
    vi.advanceTimersByTime(milliseconds);
    fixture.detectChanges();
  };

  const press = (key: string): KeyboardEvent => {
    const event = new KeyboardEvent('keydown', { key, cancelable: true, bubbles: true });
    input().dispatchEvent(event);
    fixture.detectChanges();
    return event;
  };

  beforeEach(async () => {
    vi.useFakeTimers();
    getDescriptionSuggestions = vi.fn().mockReturnValue(of(suggestions));

    await TestBed.configureTestingModule({
      imports: [Host],
      providers: [
        {
          provide: TransactionService,
          useValue: { getDescriptionSuggestions },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Host);
    host = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('does not query while the text is shorter than two characters', () => {
    type('m');
    advance(1000);

    expect(getDescriptionSuggestions).not.toHaveBeenCalled();
    expect(options()).toEqual([]);
  });

  it('debounces the search and passes the current transaction type', () => {
    type('me');
    advance(249);

    expect(getDescriptionSuggestions).not.toHaveBeenCalled();

    advance(1);

    expect(getDescriptionSuggestions).toHaveBeenCalledWith('me', 'Expense', 8, false);
    expect(options().map((option) => option.textContent?.trim())).toEqual(['Mercadona', 'Mercado']);
  });

  it.each(['Transfer', 'LoanPayment'] as const)(
    'searches %s history when the form uses that type',
    (transactionType) => {
      host.type.set(transactionType);
      fixture.detectChanges();

      type('pay');
      advance(250);

      expect(getDescriptionSuggestions).toHaveBeenCalledWith('pay', transactionType, 8, false);
    },
  );

  it('searches all transaction types when searchAllTypes is enabled', () => {
    host.searchAllTypes.set(true);
    fixture.detectChanges();

    type('me');
    advance(250);

    expect(getDescriptionSuggestions).toHaveBeenCalledWith('me', null, 8, true);
  });

  it('uses the configured input id and derives unique suggestion ids from it', () => {
    host.inputId.set('transaction-description');
    fixture.detectChanges();

    const customInput = fixture.nativeElement.querySelector(
      '#transaction-description',
    ) as HTMLInputElement;
    expect(customInput).not.toBeNull();

    customInput.value = 'me';
    customInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    advance(250);

    expect(
      fixture.nativeElement.querySelector('#transaction-description-suggestions'),
    ).not.toBeNull();
    expect(
      fixture.nativeElement.querySelector('#transaction-description-suggestion-0'),
    ).not.toBeNull();
  });

  it('highlights a suggestion when the query differs only by accents', () => {
    getDescriptionSuggestions.mockReturnValue(
      of([
        {
          description: 'Café',
          lastUsed: '2026-12-01',
          usageCount: 1,
          categoryId: null,
          categoryName: null,
          categoryColor: null,
        },
      ]),
    );

    type('cafe');
    advance(250);

    const mark = fixture.nativeElement.querySelector('mark') as HTMLElement;
    expect(mark.textContent).toBe('Café');
  });

  it('keeps free text that was not selected', () => {
    type('Mercadona sin seleccionar');
    advance(250);

    expect(host.form.description().value()).toBe('Mercadona sin seleccionar');
  });

  it('moves the active option with the arrow keys and selects it with Enter', () => {
    type('me');
    advance(250);

    press('ArrowDown');

    expect(input().getAttribute('aria-activedescendant')).toBe('description-suggestion-1');

    const event = press('Enter');

    expect(event.defaultPrevented).toBe(true);
    expect(host.form.description().value()).toBe('Mercado');
    expect(options()).toEqual([]);
    expect(input().value).toBe('Mercado');
  });

  it('closes the panel with Escape without changing the value', () => {
    type('me');
    advance(250);

    const event = press('Escape');

    expect(event.defaultPrevented).toBe(true);
    expect(options()).toEqual([]);
    expect(host.form.description().value()).toBe('me');
  });

  it('selects an option with the mouse', () => {
    type('me');
    advance(250);

    options()[1].dispatchEvent(new MouseEvent('mousedown', { bubbles: true }));
    options()[1].click();
    fixture.detectChanges();

    expect(host.form.description().value()).toBe('Mercado');
    expect(options()).toEqual([]);
  });

  it('does not reopen the panel after selecting an option while another search was pending', () => {
    type('me');
    advance(250);

    type('merc');
    options()[0].click();
    advance(250);

    expect(getDescriptionSuggestions).toHaveBeenCalledTimes(1);
    expect(options()).toEqual([]);
    expect(host.form.description().value()).toBe('Mercadona');
  });

  it('does not search for transaction types that have no suggestions', () => {
    host.type.set('OpeningBalance');
    fixture.detectChanges();

    type('me');
    advance(250);

    expect(getDescriptionSuggestions).not.toHaveBeenCalled();
    expect(options()).toEqual([]);
  });

  it('closes the panel when the transaction type changes', () => {
    type('me');
    advance(250);

    expect(options().length).toBe(2);

    host.type.set('Income');
    fixture.detectChanges();

    expect(options()).toEqual([]);
  });

  it('is disabled while the form is submitting', () => {
    host.submitting.set(true);
    fixture.detectChanges();

    expect(input().disabled).toBe(true);
  });

  it('marks the field as touched when focus leaves the control', () => {
    input().dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: null }));
    fixture.detectChanges();

    expect(host.form.description().touched()).toBe(true);
  });
});

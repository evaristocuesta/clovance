import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideTestTransloco } from '@testing/test-transloco';

import { AccountService } from '@features/accounts/services/account.service';
import { CategoryService } from '@features/categories/services/category.service';
import { ConfirmDialog } from '@shared/ui/confirm-dialog/confirm-dialog';
import { DialogService } from '@shared/ui/dialog/dialog.service';
import { ToastService } from '@shared/ui/toast/toast.service';
import { RecurringTransaction } from '../models/recurring-transaction.model';
import { RecurringForm } from '../recurring-form/recurring-form';
import { RecurringTransactionService } from '../services/recurring-transaction.service';
import { Recurring } from './recurring';
import { Subject } from 'rxjs';

const activeRule: RecurringTransaction = {
  id: 'rule-1',
  type: 'Expense',
  description: 'Rent',
  amount: 750,
  principalAmount: null,
  accountId: 'checking',
  toAccountId: null,
  categoryId: 'rent',
  frequency: 'Monthly',
  interval: 1,
  startDate: '2026-03-01',
  endDate: null,
  lastGeneratedDate: null,
  nextOccurrenceDate: '2026-03-01',
  status: 'Active',
  lastErrorCode: null,
  version: 1,
};

describe('Recurring', () => {
  let fixture: ComponentFixture<Recurring>;
  let component: Recurring;
  let getRecurringTransactions: ReturnType<typeof vi.fn>;
  let pauseRecurringTransaction: ReturnType<typeof vi.fn>;
  let deleteRecurringTransaction: ReturnType<typeof vi.fn>;
  let dialogOpen: ReturnType<typeof vi.fn>;
  let toastSuccess: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    getRecurringTransactions = vi.fn().mockReturnValue(of([activeRule]));
    pauseRecurringTransaction = vi.fn().mockReturnValue(of({ ...activeRule, status: 'Paused' }));
    deleteRecurringTransaction = vi.fn().mockReturnValue(of(void 0));
    dialogOpen = vi.fn().mockReturnValue({ closed: of(false) });
    toastSuccess = vi.fn();

    await TestBed.configureTestingModule({
      imports: [Recurring],
      providers: [
        provideTestTransloco(),
        {
          provide: RecurringTransactionService,
          useValue: {
            getRecurringTransactions,
            pauseRecurringTransaction,
            resumeRecurringTransaction: vi.fn().mockReturnValue(of(activeRule)),
            deleteRecurringTransaction,
          },
        },
        {
          provide: AccountService,
          useValue: {
            getAccounts: () =>
              of([
                {
                  id: 'checking',
                  name: 'Everyday Checking',
                  type: 'Checking',
                  currency: 'EUR',
                  version: 0,
                },
              ]),
            getCurrencies: () => of([{ code: 'EUR', name: 'Euro', symbol: '€' }]),
          },
        },
        {
          provide: CategoryService,
          useValue: {
            getCategories: () =>
              of([
                {
                  id: 'home',
                  name: 'Home',
                  type: 'Expense',
                  parentId: null,
                  parentName: null,
                  color: '#22C55E',
                  sortOrder: 0,
                  isArchived: false,
                  usageCount: 0,
                  version: 1,
                },
                {
                  id: 'rent',
                  name: 'Rent',
                  type: 'Expense',
                  parentId: 'home',
                  parentName: 'Home',
                  color: null,
                  sortOrder: 1,
                  isArchived: false,
                  usageCount: 0,
                  version: 1,
                },
              ]),
          },
        },
        { provide: DialogService, useValue: { open: dialogOpen } },
        { provide: ToastService, useValue: { success: toastSuccess } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Recurring);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('shows the rule with account, category, frequency, amount and status', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Rent');
    expect(text).toContain('Everyday Checking');
    expect(text).toContain('Every month');
    expect(text).toContain('Active');
    expect(text).toContain('€750.00');
  });

  it('renders the category as a colored badge with parent title like transaction cards', () => {
    const badge = fixture.nativeElement.querySelector('article span[title]') as HTMLElement | null;
    const dot = badge?.querySelector('span[style]') as HTMLElement | null;

    expect(badge).not.toBeNull();
    expect(badge?.textContent).toContain('Rent');
    expect(badge?.getAttribute('title')).toBe('Home · Rent');
    expect(badge?.className).toContain('rounded-full');
    expect(badge?.className).toContain('bg-gray-50');
    expect(dot?.style.backgroundColor).toBe('rgb(34, 197, 94)');
  });

  it('shows a neutral badge for an unavailable category', async () => {
    getRecurringTransactions.mockReturnValue(of([{ ...activeRule, categoryId: 'missing' }]));
    const unknownFixture = TestBed.createComponent(Recurring);
    unknownFixture.detectChanges();
    await unknownFixture.whenStable();

    const badge = unknownFixture.nativeElement.querySelector(
      'article span[title]',
    ) as HTMLElement | null;
    const dot = badge?.querySelector('span[style]') as HTMLElement | null;

    expect(badge?.textContent).toContain('Unavailable category');
    expect(badge?.getAttribute('title')).toBe('Unavailable category');
    expect(dot?.style.backgroundColor).toBe('rgb(148, 163, 184)');
    unknownFixture.destroy();
  });

  it('shows the dashed uncategorized badge when a categorizable rule has no category', async () => {
    getRecurringTransactions.mockReturnValue(of([{ ...activeRule, categoryId: null }]));
    const uncategorizedFixture = TestBed.createComponent(Recurring);
    uncategorizedFixture.detectChanges();
    await uncategorizedFixture.whenStable();

    const text = uncategorizedFixture.nativeElement.textContent as string;
    const pill = Array.from(
      uncategorizedFixture.nativeElement.querySelectorAll(
        'article span',
      ) as NodeListOf<HTMLElement>,
    ).find((span) => span.textContent?.trim() === 'Uncategorized');

    expect(text).toContain('Uncategorized');
    expect(pill?.className).toContain('border-dashed');
    expect(uncategorizedFixture.nativeElement.querySelector('article span[title]')).toBeNull();
    uncategorizedFixture.destroy();
  });

  it('does not show a category badge for transfers', async () => {
    getRecurringTransactions.mockReturnValue(
      of([{ ...activeRule, type: 'Transfer', toAccountId: 'savings', categoryId: null }]),
    );
    const transferFixture = TestBed.createComponent(Recurring);
    transferFixture.detectChanges();
    await transferFixture.whenStable();

    const text = transferFixture.nativeElement.textContent as string;
    expect(text).toContain('Everyday Checking →');
    expect(text).not.toContain('Uncategorized');
    expect(transferFixture.nativeElement.querySelector('article span[title]')).toBeNull();
    transferFixture.destroy();
  });

  it('pauses an active rule and reloads the list', () => {
    const pauseButton = Array.from(
      fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
    ).find((button) => button.textContent?.includes('Pause'));

    pauseButton?.click();

    expect(pauseRecurringTransaction).toHaveBeenCalledWith('rule-1');
    expect(toastSuccess).toHaveBeenCalled();
    expect(getRecurringTransactions).toHaveBeenCalledTimes(2);
  });

  it('opens the form to add a rule with accounts and categories', () => {
    const addButton = Array.from(
      fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
    ).find((button) => button.textContent?.includes('Add recurring'));

    addButton?.click();

    expect(dialogOpen).toHaveBeenCalledWith(
      RecurringForm,
      expect.objectContaining({
        data: expect.objectContaining({
          accounts: expect.any(Array),
          categories: expect.any(Array),
        }),
      }),
    );
  });

  it('styles card actions like account cards with the same responsive grid', () => {
    const actionGrid = fixture.nativeElement.querySelector('article .grid') as HTMLElement;
    const buttons = Array.from(actionGrid.querySelectorAll('button')) as HTMLButtonElement[];
    const editButton = buttons.find((button) => button.textContent?.includes('Edit'))!;
    const pauseButton = buttons.find((button) => button.textContent?.includes('Pause'))!;
    const deleteButton = buttons.find((button) => button.textContent?.includes('Delete'))!;

    expect(actionGrid.className).toContain('w-full');
    expect(actionGrid.className).toContain('grid-cols-1');
    expect(actionGrid.className).toContain('lg:grid-cols-2');
    expect(actionGrid.className).toContain('xl:grid-cols-3');
    expect(buttons.map((button) => button.textContent?.trim())).toEqual([
      expect.stringContaining('Pause'),
      expect.stringContaining('Edit'),
      expect.stringContaining('Delete'),
    ]);

    expect(editButton.className).toContain('w-full');
    expect(editButton.className).toContain('bg-primary-700');
    expect(editButton.querySelector('app-icon')?.className).toContain('w-6 h-6');

    expect(pauseButton.className).toContain('w-full');
    expect(pauseButton.className).toContain('border-gray-300');
    expect(pauseButton.className).toContain('lg:col-span-2');
    expect(pauseButton.className).toContain('xl:col-span-1');
    expect(pauseButton.querySelector('app-icon')?.className).toContain('w-6 h-6');

    expect(deleteButton.className).toContain('w-full');
    expect(deleteButton.className).toContain('bg-red-600');
    expect(deleteButton.querySelector('app-icon')?.className).toContain('w-6 h-6');
  });

  it('shows resume first and full width on the two-column layout when paused', async () => {
    getRecurringTransactions.mockReturnValue(of([{ ...activeRule, status: 'Paused' }]));
    const pausedFixture = TestBed.createComponent(Recurring);
    pausedFixture.detectChanges();
    await pausedFixture.whenStable();

    const buttons = Array.from(
      pausedFixture.nativeElement.querySelectorAll(
        'article .grid button',
      ) as NodeListOf<HTMLButtonElement>,
    );

    expect(buttons.map((button) => button.textContent?.trim())).toEqual([
      expect.stringContaining('Resume'),
      expect.stringContaining('Edit'),
      expect.stringContaining('Delete'),
    ]);
    expect(buttons[0].className).toContain('lg:col-span-2');
    expect(buttons[0].className).toContain('xl:col-span-1');
    pausedFixture.destroy();
  });

  it('confirms before deleting and then deletes the rule', () => {
    const closed = new Subject<boolean>();
    dialogOpen.mockReturnValue({ closed });

    const deleteButton = Array.from(
      fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
    ).find((button) => button.textContent?.includes('Delete'));

    deleteButton?.click();
    expect(dialogOpen).toHaveBeenCalledWith(
      ConfirmDialog,
      expect.objectContaining({ data: expect.objectContaining({ danger: true }) }),
    );

    closed.next(true);
    closed.complete();

    expect(deleteRecurringTransaction).toHaveBeenCalledWith('rule-1');
    expect(toastSuccess).toHaveBeenCalled();
    expect(getRecurringTransactions).toHaveBeenCalledTimes(2);
  });

  it('shows the empty state when there are no rules', async () => {
    getRecurringTransactions.mockReturnValue(of([]));
    const emptyFixture = TestBed.createComponent(Recurring);
    emptyFixture.detectChanges();
    await emptyFixture.whenStable();

    expect(emptyFixture.nativeElement.textContent).toContain('No recurring transactions yet');
    emptyFixture.destroy();
  });

  it('shows a needs-attention error and does not offer pause', async () => {
    getRecurringTransactions.mockReturnValue(
      of([
        {
          ...activeRule,
          status: 'NeedsAttention',
          lastErrorCode: 'accounts.account.not_found',
        },
      ]),
    );
    const errorFixture = TestBed.createComponent(Recurring);
    errorFixture.detectChanges();
    await errorFixture.whenStable();

    const text = errorFixture.nativeElement.textContent as string;
    expect(text).toContain('Needs attention');
    expect(text).toContain('Account not found.');
    expect(text).not.toContain('Pause');
    errorFixture.destroy();
  });
});

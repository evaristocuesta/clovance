import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';

import { Category } from '@features/categories/models/category.model';
import { CategoryService } from '@features/categories/services/category.service';
import { provideTestTransloco } from '@testing/test-transloco';
import { DescriptionAutocomplete } from '../description-autocomplete/description-autocomplete';
import { TransactionsFilter } from './transactions-filter';

describe('TransactionsFilter', () => {
  let component: TransactionsFilter;
  let fixture: ComponentFixture<TransactionsFilter>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TransactionsFilter],
    }).compileComponents();

    fixture = TestBed.createComponent(TransactionsFilter);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('reuses the description autocomplete across all transaction types', () => {
    const autocomplete = fixture.debugElement.query(By.directive(DescriptionAutocomplete))
      .componentInstance as DescriptionAutocomplete;

    expect(autocomplete.searchAllTypes()).toBe(true);
    expect(autocomplete.inputId()).toBe('transaction-description');
    expect(fixture.nativeElement.querySelector('#transaction-description')).not.toBeNull();
  });

  it('shows a validation error when the description search exceeds the maximum length', () => {
    const descriptionInput: HTMLInputElement = fixture.nativeElement.querySelector(
      '#transaction-description',
    );
    descriptionInput.value = 'a'.repeat(251);
    descriptionInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Search text must be 250 characters or fewer',
    );
  });

  it('preselects the initial account', async () => {
    const freshFixture = TestBed.createComponent(TransactionsFilter);
    freshFixture.componentRef.setInput('accounts', [
      {
        id: 'acc-1',
        name: 'Everyday Checking',
        type: 'Checking',
        currency: 'EUR',
        balance: 0,
        version: 0,
      },
    ]);
    freshFixture.componentRef.setInput('initialAccountId', 'acc-1');
    freshFixture.detectChanges();
    await freshFixture.whenStable();

    const accountTrigger: HTMLButtonElement =
      freshFixture.nativeElement.querySelector('#transaction-account');

    expect(accountTrigger.textContent).toContain('Everyday Checking');
    freshFixture.destroy();
  });
});

describe('TransactionsFilter category ordering', () => {
  const category = (
    id: string,
    name: string,
    type: Category['type'],
    sortOrder: number,
    parentId: string | null = null,
  ): Category => ({
    id,
    name,
    type,
    parentId,
    parentName: null,
    color: null,
    sortOrder,
    isArchived: false,
    usageCount: 0,
    version: 1,
  });

  it('follows the per-type order from category management and keeps children under their parent', async () => {
    const categories: Category[] = [
      category('home', 'Home', 'Expense', 1),
      category('everyday', 'Everyday', 'Expense', 0),
      category('groceries', 'Groceries', 'Expense', 0, 'everyday'),
      category('salary', 'Salary', 'Income', 0),
      category('bonus', 'Bonus', 'Income', 1),
    ];

    await TestBed.configureTestingModule({
      imports: [TransactionsFilter],
      providers: [
        provideHttpClient(),
        provideTestTransloco(),
        {
          provide: CategoryService,
          useValue: { getCategories: () => of(categories) },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(TransactionsFilter);
    fixture.detectChanges();
    await fixture.whenStable();

    const trigger = fixture.nativeElement.querySelector(
      '#transaction-category',
    ) as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();

    const optionLabels = Array.from(
      document.querySelectorAll('#transaction-category-listbox [role="option"]'),
    ).map((option) => option.textContent?.trim());

    expect(optionLabels).toEqual([
      'All categories',
      'Everyday',
      'Groceries',
      'Home',
      'Salary',
      'Bonus',
    ]);
    fixture.destroy();
  });
});

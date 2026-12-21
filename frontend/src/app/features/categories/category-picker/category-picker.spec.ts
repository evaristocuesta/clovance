import { TestBed } from '@angular/core/testing';
import { provideTestTransloco } from '@testing/test-transloco';

import { Category } from '../models/category.model';
import { CategoryPicker } from './category-picker';

describe('CategoryPicker', () => {
  const categories: Category[] = [
    {
      id: 'everyday',
      name: 'Everyday',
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
      id: 'groceries',
      name: 'Groceries',
      type: 'Expense',
      parentId: 'everyday',
      parentName: 'Everyday',
      color: null,
      sortOrder: 0,
      isArchived: false,
      usageCount: 0,
      version: 1,
    },
    {
      id: 'archived',
      name: 'Archived',
      type: 'Expense',
      parentId: null,
      parentName: null,
      color: null,
      sortOrder: 1,
      isArchived: true,
      usageCount: 0,
      version: 1,
    },
    {
      id: 'salary',
      name: 'Salary',
      type: 'Income',
      parentId: null,
      parentName: null,
      color: null,
      sortOrder: 0,
      isArchived: false,
      usageCount: 0,
      version: 1,
    },
  ];

  it('groups the active categories of the requested type', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryPicker],
      providers: [provideTestTransloco()],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryPicker);
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('type', 'Expense');
    fixture.componentInstance.value.set('');
    fixture.detectChanges();

    const groups = fixture.componentInstance.groups();

    expect(groups.length).toBe(1);
    expect(groups[0].root.name).toBe('Everyday');
    expect(groups[0].children.map((child) => child.name)).toEqual(['Groceries']);
    const selectGroup = fixture.componentInstance.selectGroups()[0];
    expect(selectGroup.hideLabel).toBe(true);
    expect(selectGroup.options.map((option) => option.depth)).toEqual([0, 1]);
    expect(selectGroup.options.map((option) => option.uppercase)).toEqual([true, false]);
  });

  it('writes the selected category to the form value and emits user selection', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryPicker],
      providers: [provideTestTransloco()],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryPicker);
    const selectionChanges: string[] = [];
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('type', 'Expense');
    fixture.componentInstance.value.set('');
    fixture.componentInstance.selectionChange.subscribe((value) => selectionChanges.push(value));
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('#category') as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();

    const options = Array.from(
      document.querySelectorAll('#category-listbox [role="option"]'),
    ) as HTMLElement[];
    const groceries = options.find((option) => option.textContent?.trim() === 'Groceries');
    groceries?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.value()).toBe('groceries');
    expect(selectionChanges).toEqual(['groceries']);
    fixture.destroy();
  });

  it('shows the selected category when the options arrive after the value', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryPicker],
      providers: [provideTestTransloco()],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryPicker);
    fixture.componentInstance.value.set('groceries');
    fixture.detectChanges();

    // The transaction form sets the stored category first and the category list loads
    // asynchronously afterwards.
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('type', 'Expense');
    fixture.detectChanges();

    expect(
      (fixture.nativeElement.querySelector('#category') as HTMLButtonElement).textContent,
    ).toContain('Groceries');
    fixture.destroy();
  });
});

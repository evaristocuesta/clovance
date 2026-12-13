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
  });

  it('writes the selected category to the form value', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryPicker],
      providers: [provideTestTransloco()],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryPicker);
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('type', 'Expense');
    fixture.componentInstance.value.set('');
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;
    select.value = 'groceries';
    select.dispatchEvent(new Event('change'));

    expect(fixture.componentInstance.value()).toBe('groceries');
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

    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;

    expect(select.value).toBe('groceries');
  });
});

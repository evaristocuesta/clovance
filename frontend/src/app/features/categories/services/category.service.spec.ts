import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { Category } from '../models/category.model';
import { CategoryService } from './category.service';

describe('CategoryService', () => {
  let service: CategoryService;
  let httpTesting: HttpTestingController;

  const expenseCategory: Category = {
    id: 'category-1',
    name: 'Groceries',
    type: 'Expense',
    parentId: null,
    parentName: null,
    color: '#22C55E',
    sortOrder: 0,
    isArchived: false,
    usageCount: 2,
    version: 1,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(CategoryService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('requests the categories with the archived and type filters', () => {
    let result: Category[] | undefined;

    service.getCategories(true, 'Expense').subscribe((categories) => (result = categories));

    const request = httpTesting.expectOne((candidate) => candidate.url === '/api/categories');

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('includeArchived')).toBe('true');
    expect(request.request.params.get('type')).toBe('Expense');

    request.flush([expenseCategory]);

    expect(result).toEqual([expenseCategory]);
  });

  it('creates a category', () => {
    service
      .createCategory({
        name: 'Groceries',
        type: 'Expense',
        parentId: null,
        color: '#22C55E',
      })
      .subscribe();

    const request = httpTesting.expectOne('/api/categories');

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      name: 'Groceries',
      type: 'Expense',
      parentId: null,
      color: '#22C55E',
    });

    request.flush(expenseCategory);
  });

  it('archives a category with a reassignment target', () => {
    service.archiveCategory('category-1', 'category-2').subscribe();

    const request = httpTesting.expectOne(
      (candidate) => candidate.url === '/api/categories/category-1',
    );

    expect(request.request.method).toBe('DELETE');
    expect(request.request.params.get('reassignTo')).toBe('category-2');

    request.flush(null);
  });

  it('sends the reorder items', () => {
    service
      .reorderCategories([
        { id: 'category-1', sortOrder: 1 },
        { id: 'category-2', sortOrder: 0 },
      ])
      .subscribe();

    const request = httpTesting.expectOne('/api/categories/reorder');

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({
      items: [
        { id: 'category-1', sortOrder: 1 },
        { id: 'category-2', sortOrder: 0 },
      ],
    });

    request.flush(null);
  });
});

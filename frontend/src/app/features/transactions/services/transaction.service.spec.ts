import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { DescriptionSuggestion, TransactionService } from './transaction.service';

describe('TransactionService', () => {
  let service: TransactionService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(TransactionService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('requests description suggestions with the query, type and limit', () => {
    let suggestions: DescriptionSuggestion[] | undefined;

    service
      .getDescriptionSuggestions('merc', 'Expense', 5)
      .subscribe((result) => (suggestions = result));

    const request = httpTesting.expectOne(
      (candidate) => candidate.url === '/api/transactions/description-suggestions',
    );

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('query')).toBe('merc');
    expect(request.request.params.get('type')).toBe('Expense');
    expect(request.request.params.get('limit')).toBe('5');

    const response: DescriptionSuggestion[] = [
      {
        description: 'Mercadona',
        lastUsed: '2026-12-01',
        usageCount: 14,
        categoryId: null,
        categoryName: null,
        categoryColor: null,
      },
    ];

    request.flush(response);

    expect(suggestions).toEqual(response);
  });

  it('omits the type when no transaction type is given', () => {
    service.getDescriptionSuggestions('merc').subscribe();

    const request = httpTesting.expectOne(
      (candidate) => candidate.url === '/api/transactions/description-suggestions',
    );

    expect(request.request.params.has('type')).toBe(false);
    expect(request.request.params.has('includeAllTypes')).toBe(false);
    expect(request.request.params.get('limit')).toBe('8');

    request.flush([]);
  });

  it('requests every transaction type when includeAllTypes is enabled', () => {
    service.getDescriptionSuggestions('merc', null, 8, true).subscribe();

    const request = httpTesting.expectOne(
      (candidate) => candidate.url === '/api/transactions/description-suggestions',
    );

    expect(request.request.params.has('type')).toBe(false);
    expect(request.request.params.get('includeAllTypes')).toBe('true');

    request.flush([]);
  });
});

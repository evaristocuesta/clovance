import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { Category, CategoryOrderItem, CategoryType, SaveCategory } from '../models/category.model';

@Service()
export class CategoryService {
  private http = inject(HttpClient);

  getCategories(includeArchived = false, type?: CategoryType): Observable<Category[]> {
    let params = new HttpParams().set('includeArchived', String(includeArchived));

    if (type) {
      params = params.set('type', type);
    }

    return this.http.get<Category[]>('/api/categories', { params });
  }

  getCategoryById(categoryId: string): Observable<Category> {
    return this.http.get<Category>(`/api/categories/${categoryId}`);
  }

  createCategory(command: SaveCategory): Observable<Category> {
    return this.http.post<Category>('/api/categories', command);
  }

  updateCategory(categoryId: string, command: SaveCategory): Observable<Category> {
    return this.http.put<Category>(`/api/categories/${categoryId}`, command);
  }

  reorderCategories(items: CategoryOrderItem[]): Observable<void> {
    return this.http.put<void>('/api/categories/reorder', { items });
  }

  archiveCategory(categoryId: string, reassignTo?: string | null): Observable<void> {
    let params = new HttpParams();

    if (reassignTo) {
      params = params.set('reassignTo', reassignTo);
    }

    return this.http.delete<void>(`/api/categories/${categoryId}`, { params });
  }

  restoreCategory(categoryId: string): Observable<void> {
    return this.http.post<void>(`/api/categories/${categoryId}/restore`, {});
  }
}

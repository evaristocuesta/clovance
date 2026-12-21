import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import {
  RecurringTransaction,
  SaveRecurringTransactionCommand,
} from '../models/recurring-transaction.model';

@Service()
export class RecurringTransactionService {
  private http = inject(HttpClient);

  getRecurringTransactions(): Observable<RecurringTransaction[]> {
    return this.http.get<RecurringTransaction[]>('/api/recurring-transactions');
  }

  getRecurringTransactionById(id: string): Observable<RecurringTransaction> {
    return this.http.get<RecurringTransaction>(`/api/recurring-transactions/${id}`);
  }

  createRecurringTransaction(
    command: SaveRecurringTransactionCommand,
  ): Observable<RecurringTransaction> {
    return this.http.post<RecurringTransaction>('/api/recurring-transactions', command);
  }

  updateRecurringTransaction(
    id: string,
    command: SaveRecurringTransactionCommand,
  ): Observable<RecurringTransaction> {
    return this.http.put<RecurringTransaction>(`/api/recurring-transactions/${id}`, command);
  }

  pauseRecurringTransaction(id: string): Observable<RecurringTransaction> {
    return this.http.post<RecurringTransaction>(`/api/recurring-transactions/${id}/pause`, {});
  }

  resumeRecurringTransaction(id: string): Observable<RecurringTransaction> {
    return this.http.post<RecurringTransaction>(`/api/recurring-transactions/${id}/resume`, {});
  }

  deleteRecurringTransaction(id: string): Observable<void> {
    return this.http.delete<void>(`/api/recurring-transactions/${id}`);
  }
}

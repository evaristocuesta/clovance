import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Transaction } from '../models/transaction.model';
import { map, Observable } from 'rxjs';

export interface TransactionFilters {
    dateFrom?: string | null;
    dateTo?: string | null;
    accountId?: string | null;
    description?: string | null;
    categoryId?: string | null;
    includeSubcategories?: boolean | null;
    cursorDate?: string | null;
    cursorId?: string | null;
    pageSize?: number | null;
}

interface TransactionDto extends Omit<Transaction, 'date'> {
    date: string;
}

interface GetTransactionsPageResponseDto {
    items: TransactionDto[];
    hasMore: boolean;
    nextCursorDate: string | null;
    nextCursorId: string | null;
}

export interface TransactionPage {
    items: Transaction[];
    hasMore: boolean;
    nextCursorDate: string | null;
    nextCursorId: string | null;
}

export type DescriptionSuggestionType = 'Income' | 'Expense' | 'Transfer' | 'LoanPayment';

export interface DescriptionSuggestion {
    description: string;
    lastUsed: string;
    usageCount: number;
    categoryId: string | null;
    categoryName: string | null;
    categoryColor: string | null;
}

export interface SaveTransactionDto {
    date: string;
    description: string;
    amount: number;
    type: 'Income' | 'Expense' | 'Transfer' | 'OpeningBalance' | 'LoanPayment';
    accountId: string;
    categoryId?: string | null;
    /** Version the edit was based on. Only sent when updating an existing transaction. */
    version?: number;
}

export interface SaveTransferCommand {
    date: string;
    description: string;
    amount: number;
    fromAccountId: string;
    toAccountId: string;
}

export interface UpdateTransferCommand extends SaveTransferCommand {
    /** Version of the transaction in the URL, and of its related leg. */
    version: number;
    relatedVersion: number;
}

export interface SaveTransferResult {
    fromTransaction: Transaction;
    toTransaction: Transaction;
}

export interface SaveLoanPaymentCommand {
    date: string;
    description: string;
    amount: number;
    principalAmount: number;
    fromAccountId: string;
    toAccountId: string;
    categoryId?: string | null;
}

export interface UpdateLoanPaymentCommand extends SaveLoanPaymentCommand {
    /** Version of the transaction in the URL, and of its related leg. */
    version: number;
    relatedVersion: number;
}

export interface SaveLoanPaymentResult {
    fromTransaction: Transaction;
    toTransaction: Transaction;
}

@Service()
export class TransactionService {
    private http = inject(HttpClient);

    getTransactionsPage(filters: TransactionFilters = {}) : Observable<TransactionPage> {

        let params = new HttpParams();

        if (filters.dateFrom) {
            params = params.set('dateFrom', filters.dateFrom);
        }

        if (filters.dateTo) {
            params = params.set('dateTo', filters.dateTo);
        }

        if (filters.accountId) {
            params = params.set('accountId', filters.accountId);
        }

        if (filters.description) {
            params = params.set('description', filters.description);
        }

        if (filters.categoryId) {
            params = params.set('categoryId', filters.categoryId);
            params = params.set('includeSubcategories', String(filters.includeSubcategories ?? false));
        }

        if (filters.cursorDate) {
            params = params.set('cursorDate', filters.cursorDate);
        }

        if (filters.cursorId) {
            params = params.set('cursorId', filters.cursorId);
        }

        if (filters.pageSize !== undefined && filters.pageSize !== null) {
            params = params.set('pageSize', String(filters.pageSize));
        }

        return this.http.get<GetTransactionsPageResponseDto>('/api/transactions/', { params }).pipe(
            map((responseDto) => this.mapGetTransactionsPageResponseDtoToTransactionPage(responseDto)),
        );
    }

    getTransactions(filters: TransactionFilters = {}) : Observable<Transaction[]> {
        return this.getTransactionsPage(filters).pipe(
            map((response) => response.items),
        );
    }

    getDescriptionSuggestions(
        query: string,
        type: DescriptionSuggestionType | null = null,
        limit = 8,
    ) : Observable<DescriptionSuggestion[]> {
        let params = new HttpParams().set('query', query).set('limit', String(limit));

        if (type) {
            params = params.set('type', type);
        }

        return this.http.get<DescriptionSuggestion[]>('/api/transactions/description-suggestions', { params });
    }

    getTransactionById(transactionId: string) : Observable<Transaction> {
        return this.http.get<Transaction>(`/api/transactions/${transactionId}`);
    }

    createTransaction(command: SaveTransactionDto) : Observable<Transaction> {
        return this.http.post<Transaction>('/api/transactions', command);
    }

    updateTransaction(transactionId: string, command: SaveTransactionDto) : Observable<Transaction> {
        return this.http.put<Transaction>(`/api/transactions/${transactionId}`, command);
    }

    deleteTransaction(transactionId: string) : Observable<void> {
        return this.http.delete<void>(`/api/transactions/${transactionId}`);
    }

    createTransfer(command: SaveTransferCommand) : Observable<SaveTransferResult> {
        return this.http.post<SaveTransferResult>('/api/transactions/transfer', command);
    }

    updateTransfer(transactionId: string, command: UpdateTransferCommand) : Observable<SaveTransferResult> {
        return this.http.put<SaveTransferResult>(`/api/transactions/transfer/${transactionId}`, command);
    }

    createLoanPayment(command: SaveLoanPaymentCommand) : Observable<SaveLoanPaymentResult> {
        return this.http.post<SaveLoanPaymentResult>('/api/transactions/loan-payment', command);
    }

    updateLoanPayment(transactionId: string, command: UpdateLoanPaymentCommand) : Observable<SaveLoanPaymentResult> {
        return this.http.put<SaveLoanPaymentResult>(`/api/transactions/loan-payment/${transactionId}`, command);
    }

    private mapGetTransactionsPageResponseDtoToTransactionPage(responseDto: GetTransactionsPageResponseDto): TransactionPage {
        return {
            items: responseDto.items.map((transactionDto) => this.mapTransactionDtoToTransaction(transactionDto)),
            hasMore: responseDto.hasMore,
            nextCursorDate: responseDto.nextCursorDate,
            nextCursorId: responseDto.nextCursorId,
        };
    }

    private mapTransactionDtoToTransaction(transactionDto: TransactionDto): Transaction {
        return {
            ...transactionDto,
            date: new Date(transactionDto.date),
        };
    }
}

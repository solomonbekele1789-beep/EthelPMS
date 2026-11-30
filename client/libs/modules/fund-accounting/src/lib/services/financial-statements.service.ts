import { Injectable, inject } from '@angular/core';
import { HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import {
  BalanceSheetDto,
  IncomeAndExpenditureDto,
  PayableBillDto,
  ReceivableInvoiceDto,
  TrialBalanceDto,
} from '../models/financial-statements.model';

@Injectable({ providedIn: 'root' })
export class FinancialStatementsService {
  private readonly api = inject(ApiService);

  getTrialBalance(asOfDate?: string): Observable<TrialBalanceDto> {
    let params = new HttpParams();
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.api.get<TrialBalanceDto>('/finance/statements/trial-balance', params);
  }

  getIncomeAndExpenditure(fromDate?: string, toDate?: string): Observable<IncomeAndExpenditureDto> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.api.get<IncomeAndExpenditureDto>('/finance/statements/income-expenditure', params);
  }

  getBalanceSheet(asOfDate?: string): Observable<BalanceSheetDto> {
    let params = new HttpParams();
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.api.get<BalanceSheetDto>('/finance/statements/balance-sheet', params);
  }

  listPayables(): Observable<PayableBillDto[]> {
    return this.api.get<PayableBillDto[]>('/finance/payables');
  }

  createPayable(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/finance/payables', payload);
  }

  payBill(billId: string, paymentAmount: number): Observable<void> {
    return this.api.post<void>(`/finance/payables/${billId}/pay`, { billId, paymentAmount });
  }

  listReceivables(): Observable<ReceivableInvoiceDto[]> {
    return this.api.get<ReceivableInvoiceDto[]>('/finance/receivables');
  }

  createReceivable(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/finance/receivables', payload);
  }

  receiveInvoice(invoiceId: string, receiptAmount: number): Observable<void> {
    return this.api.post<void>(`/finance/receivables/${invoiceId}/receive`, { invoiceId, receiptAmount });
  }
}

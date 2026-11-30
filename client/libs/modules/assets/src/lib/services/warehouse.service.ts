import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import {
  WarehouseDto,
  CreateWarehouseRequest,
  StockBatchDto,
  StockRequisitionDto,
  StockTransferDto,
} from '../models/warehouse.model';

@Injectable({ providedIn: 'root' })
export class WarehouseService {
  private readonly api = inject(ApiService);

  // Warehouses
  listWarehouses(activeOnly = false): Observable<WarehouseDto[]> {
    return this.api.get<WarehouseDto[]>('/assets/warehouses', { activeOnly });
  }

  createWarehouse(request: CreateWarehouseRequest): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/assets/warehouses', request);
  }

  // Stock Batches
  listStockBatches(params: {
    warehouseId?: string;
    stockItemId?: string;
    expiringOnly?: boolean;
  }): Observable<StockBatchDto[]> {
    const qp: Record<string, string | boolean | undefined> = {};
    if (params.warehouseId) qp['warehouseId'] = params.warehouseId;
    if (params.stockItemId) qp['stockItemId'] = params.stockItemId;
    if (params.expiringOnly) qp['expiringOnly'] = params.expiringOnly;
    return this.api.get<StockBatchDto[]>('/assets/stock-batches', qp);
  }

  // Stock Requisitions
  listStockRequisitions(params: {
    warehouseId?: string;
    status?: string;
  }): Observable<StockRequisitionDto[]> {
    const qp: Record<string, string | undefined> = {};
    if (params.warehouseId) qp['warehouseId'] = params.warehouseId;
    if (params.status) qp['status'] = params.status;
    return this.api.get<StockRequisitionDto[]>('/assets/requisitions', qp);
  }

  approveRequisition(id: string): Observable<void> {
    return this.api.post<void>(`/assets/requisitions/${id}/approve`, {});
  }

  // Stock Transfers
  listStockTransfers(params: {
    warehouseId?: string;
    status?: string;
  }): Observable<StockTransferDto[]> {
    const qp: Record<string, string | undefined> = {};
    if (params.warehouseId) qp['warehouseId'] = params.warehouseId;
    if (params.status) qp['status'] = params.status;
    return this.api.get<StockTransferDto[]>('/assets/transfers', qp);
  }
}

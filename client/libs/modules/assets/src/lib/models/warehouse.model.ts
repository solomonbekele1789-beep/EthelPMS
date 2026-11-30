export interface WarehouseDto {
  id: string;
  code: string;
  name: string;
  locationAddress?: string;
  managerUserId?: string;
  isActive: boolean;
}

export interface CreateWarehouseRequest {
  code: string;
  name: string;
  locationAddress?: string;
  officeId?: string;
  managerUserId?: string;
}

export interface StockBatchDto {
  id: string;
  stockItemId: string;
  stockItemName?: string;
  warehouseId: string;
  warehouseName?: string;
  batchNumber: string;
  quantityAvailable: number;
  unitCost: number;
  currencyCode: string;
  receivedDate: string;
  expiryDate?: string;
  isExpiringSoon: boolean;
  isExpired: boolean;
}

export interface StockRequisitionDto {
  id: string;
  requisitionNumber: string;
  warehouseId: string;
  warehouseName?: string;
  status: string;
  lineCount: number;
  projectId?: string;
  createdAt: string;
}

export interface StockTransferDto {
  id: string;
  transferNumber: string;
  fromWarehouseId: string;
  fromWarehouseName?: string;
  toWarehouseId: string;
  toWarehouseName?: string;
  status: string;
  transferDate: string;
  notes?: string;
}

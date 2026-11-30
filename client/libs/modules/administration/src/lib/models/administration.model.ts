export interface OfficeFacilityDto {
  id: string;
  code: string;
  name: string;
  facilityType: number;
  address: string;
  capacity: number;
  monthlyLeaseCost?: number;
  currencyCode: string;
  leaseEndDate?: string;
  isActive: boolean;
}

export interface OfficeSupplyItemDto {
  id: string;
  sku: string;
  name: string;
  category: string;
  unitOfMeasure: string;
  quantityOnHand: number;
  reorderLevel: number;
  needsReorder: boolean;
}

export interface AdminServiceRequestDto {
  id: string;
  requestNumber: string;
  category: number;
  priority: number;
  subject: string;
  description: string;
  neededByDate?: string;
  status: number;
  completedAt?: string;
  resolutionNotes?: string;
}

export interface AdministrationSummaryDto {
  activeFacilities: number;
  supplyItemsCount: number;
  lowStockSupplies: number;
  openRequests: number;
}

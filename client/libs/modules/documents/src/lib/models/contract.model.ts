export type ContractCategory =
  | 'SupplyGrant'
  | 'ServiceAgreement'
  | 'Employment'
  | 'Lease'
  | 'PartnerMOU';

export interface ContractRecordDto {
  id: string;
  contractNumber: string;
  title: string;
  counterpartyName: string;
  contractCategory: ContractCategory;
  startDate: string;
  endDate: string;
  contractValue?: number;
  currencyCode?: string;
  projectId?: string;
  daysUntilExpiry: number;
}

export interface CreateContractRecordRequest {
  contractNumber: string;
  title: string;
  counterpartyName: string;
  contractCategory: ContractCategory;
  startDate: string;
  endDate: string;
  contractValue?: number;
  currencyCode?: string;
  projectId?: string;
  fileUrl?: string;
}

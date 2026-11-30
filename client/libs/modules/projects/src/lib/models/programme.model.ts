export interface Programme {
  id: string;
  code: string;
  name: string;
  description?: string;
  sector: string;
  startDate: string;
  endDate?: string;
  totalBudgetTarget: number;
  currencyCode: string;
  programmeManagerId?: string;
  programmeManagerName?: string;
  status: ProgrammeStatus;
  projectsCount?: number;
  actualSpent?: number;
  organizationId: string;
}

export enum ProgrammeStatus {
  Draft = 'Draft',
  Approved = 'Approved',
  Rejected = 'Rejected'
}

export interface CreateProgrammeDto {
  code: string;
  name: string;
  sector: string;
  startDate: string;
  totalBudgetTarget: number;
  currencyCode: string;
  description?: string;
  endDate?: string;
  programmeManagerId?: string;
}

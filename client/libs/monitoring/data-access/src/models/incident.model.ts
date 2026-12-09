export type IncidentSeverity = 'Critical' | 'High' | 'Medium' | 'Low' | 'Informational';
export type IncidentScope = 'TenantSpecific' | 'MultiTenant' | 'Platform';
export type IncidentStatus =
  | 'New'
  | 'Acknowledged'
  | 'Investigating'
  | 'InProgress'
  | 'Resolved'
  | 'Reopened';

export interface IncidentSummary {
  id: string;
  incidentNumber: number;
  title: string;
  scope: IncidentScope;
  severity: IncidentSeverity;
  status: IncidentStatus;
  category: string;
  affectedModule: string | null;
  affectedTenantCount: number;
  occurrenceCount: number;
  firstOccurrenceAt: string;
  lastOccurrenceAt: string;
}

export interface IncidentOccurrence {
  id: string;
  systemEventId: string;
  tenantId: string | null;
  tenantName: string | null;
  occurredAt: string;
  traceId: string;
}

export interface IncidentNote {
  id: string;
  content: string;
  createdBy: string;
  createdAt: string;
}

export interface AffectedTenant {
  tenantId: string;
  tenantName: string;
  occurrenceCount: number;
}

export interface IncidentDetail extends IncidentSummary {
  affectedEndpoint: string | null;
  primaryErrorCode: string | null;
  primaryExceptionType: string | null;
  errorDescription: string | null;
  suspectedRootCause: string | null;
  emergencyRecommendation: string | null;
  permanentRecommendation: string | null;
  resolvedAt: string | null;
  assignedTo: string | null;
  acknowledgedAt: string | null;
  fingerprint: string;
  organizationId: string | null;
  occurrences: IncidentOccurrence[];
  notes: IncidentNote[];
  affectedTenants: AffectedTenant[];
  stackTrace: string | null;
}

export interface IncidentFilters {
  scope?: IncidentScope;
  severity?: IncidentSeverity[];
  status?: IncidentStatus[];
  module?: string;
  tenantId?: string;
  fromDate?: string;
  toDate?: string;
  search?: string;
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

export interface MonitoringPagedResult<T> {
  success?: boolean;
  items?: T[];
  data?: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages?: number;
}

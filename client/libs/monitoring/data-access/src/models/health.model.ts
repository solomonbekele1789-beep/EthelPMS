import { IncidentSummary } from './incident.model';

export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy' | 'Unknown';

export interface HealthCheckResult {
  checkName: string;
  checkType: string;
  status: HealthStatus;
  description: string | null;
  durationMs: number;
  checkedAt: string;
}

export interface SystemHealthSummary {
  overallStatus: HealthStatus;
  lastCheckedAt: string;
  checks: HealthCheckResult[];
  activeCriticalIncidents: number;
  activeWarnings: number;
  affectedTenantCount: number;
  unacknowledgedCount: number;
}

export interface TenantHealth {
  tenantId: string;
  tenantName: string;
  plan: string;
  status: 'Healthy' | 'Warning' | 'Incident' | 'Critical';
  activeIncidentCount: number;
  lastActivityAt: string | null;
}

export interface PlatformHealthDashboard {
  healthSummary: SystemHealthSummary;
  recentIncidents: IncidentSummary[];
  activeWarnings: IncidentSummary[];
  unhealthyTenants: TenantHealth[];
  totalOpenIncidents: number;
}

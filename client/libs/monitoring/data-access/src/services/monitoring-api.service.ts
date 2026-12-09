import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CORE_CONFIG } from '@ethelpms/shared/core';
import {
  IncidentDetail,
  IncidentFilters,
  IncidentNote,
  IncidentSummary,
  MonitoringPagedResult,
} from '../models/incident.model';
import {
  PlatformHealthDashboard,
  SystemHealthSummary,
  TenantHealth,
} from '../models/health.model';
import {
  AlertThreshold,
  UpdateAlertThresholdDto,
} from '../models/alert-threshold.model';

@Injectable({ providedIn: 'root' })
export class MonitoringApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CORE_CONFIG);

  private get baseUrl(): string {
    return `${this.config.apiBaseUrl.replace(/\/api\/v1\/?$/, '')}/api/monitoring`;
  }

  getIncidents(filters: IncidentFilters): Observable<MonitoringPagedResult<IncidentSummary>> {
    return this.http.get<MonitoringPagedResult<IncidentSummary>>(
      `${this.baseUrl}/incidents`,
      { params: this.buildParams(filters) }
    );
  }

  getIncidentDetail(id: string): Observable<IncidentDetail> {
    return this.http.get<IncidentDetail>(`${this.baseUrl}/incidents/${id}`);
  }

  acknowledgeIncident(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/incidents/${id}/acknowledge`, {});
  }

  assignIncident(id: string, assignedTo: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/incidents/${id}/assign`, { assignedTo });
  }

  startInvestigation(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/incidents/${id}/investigate`, {});
  }

  resolveIncident(id: string, resolutionNote?: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/incidents/${id}/resolve`, {
      resolutionNote: resolutionNote || null,
    });
  }

  reopenIncident(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/incidents/${id}/reopen`, {});
  }

  addNote(id: string, content: string): Observable<IncidentNote> {
    return this.http.post<IncidentNote>(`${this.baseUrl}/incidents/${id}/notes`, { content });
  }

  getHealthSummary(): Observable<SystemHealthSummary> {
    return this.http.get<SystemHealthSummary>(`${this.baseUrl}/health/summary`);
  }

  getTenantHealth(): Observable<TenantHealth[]> {
    return this.http.get<TenantHealth[]>(`${this.baseUrl}/health/tenants`);
  }

  getPlatformDashboard(): Observable<PlatformHealthDashboard> {
    return this.http.get<PlatformHealthDashboard>(`${this.baseUrl}/health/dashboard`);
  }

  getAlertThresholds(): Observable<AlertThreshold[]> {
    return this.http.get<AlertThreshold[]>(`${this.baseUrl}/thresholds`);
  }

  updateAlertThreshold(id: string, dto: UpdateAlertThresholdDto): Observable<AlertThreshold> {
    return this.http.put<AlertThreshold>(`${this.baseUrl}/thresholds/${id}`, dto);
  }

  private buildParams(filters: IncidentFilters): HttpParams {
    let params = new HttpParams()
      .set('page', filters.page.toString())
      .set('pageSize', filters.pageSize.toString());

    if (filters.scope) params = params.set('scope', filters.scope);
    if (filters.module) params = params.set('module', filters.module);
    if (filters.tenantId) params = params.set('tenantId', filters.tenantId);
    if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
    if (filters.toDate) params = params.set('toDate', filters.toDate);
    if (filters.search) params = params.set('search', filters.search);
    if (filters.sortBy) params = params.set('sortBy', filters.sortBy);
    if (filters.sortDirection) params = params.set('sortDirection', filters.sortDirection);

    filters.severity?.forEach((s) => {
      params = params.append('severity', s);
    });
    filters.status?.forEach((s) => {
      params = params.append('status', s);
    });

    return params;
  }
}

import { Injectable, computed, inject, signal } from '@angular/core';
import { MonitoringApiService } from '../services/monitoring-api.service';
import {
  IncidentDetail,
  IncidentFilters,
  IncidentSummary,
} from '../models/incident.model';
import {
  HealthStatus,
  PlatformHealthDashboard,
  SystemHealthSummary,
  TenantHealth,
} from '../models/health.model';
import {
  AlertThreshold,
  UpdateAlertThresholdDto,
} from '../models/alert-threshold.model';

@Injectable({ providedIn: 'root' })
export class MonitoringStore {
  private readonly api = inject(MonitoringApiService);

  readonly incidents = signal<IncidentSummary[]>([]);
  readonly totalIncidents = signal<number>(0);
  readonly selectedIncident = signal<IncidentDetail | null>(null);
  readonly healthSummary = signal<SystemHealthSummary | null>(null);
  readonly dashboard = signal<PlatformHealthDashboard | null>(null);
  readonly tenantHealth = signal<TenantHealth[]>([]);
  readonly thresholds = signal<AlertThreshold[]>([]);
  readonly loading = signal<boolean>(false);
  readonly error = signal<string | null>(null);

  readonly criticalCount = computed(
    () =>
      this.healthSummary()?.activeCriticalIncidents ??
      this.incidents().filter((i) => i.severity === 'Critical' && i.status !== 'Resolved').length
  );

  readonly unresolvedCount = computed(
    () =>
      this.dashboard()?.totalOpenIncidents ??
      this.incidents().filter((i) => i.status !== 'Resolved').length
  );

  readonly platformStatus = computed<HealthStatus>(
    () => this.healthSummary()?.overallStatus ?? this.dashboard()?.healthSummary.overallStatus ?? 'Unknown'
  );

  loadIncidents(filters: IncidentFilters): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getIncidents(filters).subscribe({
      next: (res) => {
        const rows = res.items ?? res.data ?? [];
        this.incidents.set(rows);
        this.totalIncidents.set(res.totalCount ?? rows.length);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.message ?? 'Failed to load incidents');
        this.loading.set(false);
      },
    });
  }

  loadIncidentDetail(id: string): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getIncidentDetail(id).subscribe({
      next: (detail) => {
        this.selectedIncident.set(detail);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.message ?? 'Failed to load incident details');
        this.loading.set(false);
      },
    });
  }

  loadHealthSummary(): void {
    this.api.getHealthSummary().subscribe({
      next: (summary) => this.healthSummary.set(summary),
      error: (err) => this.error.set(err?.message ?? 'Failed to load health summary'),
    });
  }

  loadPlatformDashboard(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getPlatformDashboard().subscribe({
      next: (data) => {
        this.dashboard.set(data);
        this.healthSummary.set(data.healthSummary);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.message ?? 'Failed to load platform dashboard');
        this.loading.set(false);
      },
    });
  }

  loadTenantHealth(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getTenantHealth().subscribe({
      next: (tenants) => {
        this.tenantHealth.set(tenants);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.message ?? 'Failed to load tenant health');
        this.loading.set(false);
      },
    });
  }

  loadAlertThresholds(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getAlertThresholds().subscribe({
      next: (rows) => {
        this.thresholds.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.message ?? 'Failed to load alert thresholds');
        this.loading.set(false);
      },
    });
  }

  acknowledgeIncident(id: string): void {
    // Optimistic update on list
    this.incidents.update((list) =>
      list.map((i) => (i.id === id ? { ...i, status: 'Acknowledged' } : i))
    );
    this.api.acknowledgeIncident(id).subscribe({
      next: () => {
        if (this.selectedIncident()?.id === id) {
          this.loadIncidentDetail(id);
        }
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to acknowledge incident'),
    });
  }

  assignIncident(id: string, assignedTo: string): void {
    this.api.assignIncident(id, assignedTo).subscribe({
      next: () => {
        if (this.selectedIncident()?.id === id) {
          this.loadIncidentDetail(id);
        }
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to assign incident'),
    });
  }

  startInvestigation(id: string): void {
    this.incidents.update((list) =>
      list.map((i) => (i.id === id ? { ...i, status: 'Investigating' } : i))
    );
    this.api.startInvestigation(id).subscribe({
      next: () => {
        if (this.selectedIncident()?.id === id) {
          this.loadIncidentDetail(id);
        }
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to start investigation'),
    });
  }

  resolveIncident(id: string, resolutionNote?: string): void {
    this.incidents.update((list) =>
      list.map((i) => (i.id === id ? { ...i, status: 'Resolved' } : i))
    );
    this.api.resolveIncident(id, resolutionNote).subscribe({
      next: () => {
        if (this.selectedIncident()?.id === id) {
          this.loadIncidentDetail(id);
        }
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to resolve incident'),
    });
  }

  reopenIncident(id: string): void {
    this.incidents.update((list) =>
      list.map((i) => (i.id === id ? { ...i, status: 'Reopened' } : i))
    );
    this.api.reopenIncident(id).subscribe({
      next: () => {
        if (this.selectedIncident()?.id === id) {
          this.loadIncidentDetail(id);
        }
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to reopen incident'),
    });
  }

  addNote(id: string, content: string): void {
    this.api.addNote(id, content).subscribe({
      next: (note) => {
        this.selectedIncident.update((current) =>
          current && current.id === id
            ? { ...current, notes: [note, ...current.notes] }
            : current
        );
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to add note'),
    });
  }

  updateAlertThreshold(id: string, dto: UpdateAlertThresholdDto): void {
    this.api.updateAlertThreshold(id, dto).subscribe({
      next: (updated) => {
        this.thresholds.update((list) => list.map((t) => (t.id === id ? updated : t)));
      },
      error: (err) => this.error.set(err?.message ?? 'Failed to update threshold'),
    });
  }
}

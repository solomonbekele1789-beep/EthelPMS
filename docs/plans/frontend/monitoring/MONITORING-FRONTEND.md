# EthelPMS — Monitoring Module Frontend Plan

**Version:** 1.0
**Date:** December 8, 2026
**App:** platform-console
**Module:** Monitoring — System Health & Incident Management
**Route prefix:** `/system-health`

> Covers: Angular feature pages, shared UI components, Signals-based state, routing, API service.
> Prerequisites: platform-console app scaffold, shared UI library, Monitoring API (backend stages 1–7) deployed.
> Cross-references: `frontend/platformadmin/PLATFORMADMIN-FRONTEND.md`, `monitoring/MONITORING-MASTER-PLAN.md`

---

## 1. App Context

The monitoring feature lives in `platform-console` (port 4201), not the tenant `web` app. It is visible only to SuperAdmin users. The `platform-console` already has an authenticated layout with a sidebar and a `PageHeaderComponent`. This feature adds a new top-level sidebar section: **System Health**.

---

## 2. Page Inventory

| Page | Route | Component | Description |
|------|-------|-----------|-------------|
| System Health Overview | `/system-health` | `SystemHealthOverviewComponent` | Platform status banner + health cards + recent incidents |
| Tenant Health | `/system-health/tenants` | `TenantHealthOverviewComponent` | Grid of all tenants with status badges |
| Incident List | `/system-health/incidents` | `IncidentListComponent` | Paginated, filterable incident table |
| Incident Detail | `/system-health/incidents/:id` | `IncidentDetailComponent` | Tabs: Overview / Timeline / Diagnostics / Recommendations / Notes |
| Platform Incidents | `/system-health/platform` | `PlatformIncidentsComponent` | Multi-tenant & platform-wide incidents grouped by shared service |
| Threshold Config | `/system-health/settings/thresholds` | `ThresholdConfigComponent` | Configure alert thresholds |

---

## 3. Routing

```typescript
// apps/platform-console/src/app/app.routes.ts (addition)
{
  path: 'system-health',
  canActivate: [AuthGuard, PermissionGuard],
  data: { permission: 'monitoring.health.view' },
  children: [
    {
      path: '',
      loadComponent: () =>
        import('./pages/system-health/overview/system-health-overview.component')
          .then(m => m.SystemHealthOverviewComponent)
    },
    {
      path: 'tenants',
      loadComponent: () =>
        import('./pages/system-health/tenant-health/tenant-health-overview.component')
          .then(m => m.TenantHealthOverviewComponent)
    },
    {
      path: 'incidents',
      loadComponent: () =>
        import('./pages/system-health/incident-list/incident-list.component')
          .then(m => m.IncidentListComponent)
    },
    {
      path: 'incidents/:id',
      loadComponent: () =>
        import('./pages/system-health/incident-detail/incident-detail.component')
          .then(m => m.IncidentDetailComponent)
    },
    {
      path: 'platform',
      loadComponent: () =>
        import('./pages/system-health/platform-incidents/platform-incidents.component')
          .then(m => m.PlatformIncidentsComponent)
    },
    {
      path: 'settings/thresholds',
      canActivate: [PermissionGuard],
      data: { permission: 'monitoring.thresholds.manage' },
      loadComponent: () =>
        import('./pages/system-health/threshold-config/threshold-config.component')
          .then(m => m.ThresholdConfigComponent)
    }
  ]
}
```

---

## 4. Shared Data Models

```typescript
// libs/monitoring/data-access/models/incident.model.ts
export type IncidentSeverity = 'Critical' | 'High' | 'Medium' | 'Low' | 'Informational';
export type IncidentScope    = 'TenantSpecific' | 'MultiTenant' | 'Platform';
export type IncidentStatus   = 'New' | 'Acknowledged' | 'Investigating' | 'InProgress' | 'Resolved' | 'Reopened';

export interface IncidentSummary {
  id: string;
  incidentNumber: number;
  title: string;
  scope: IncidentScope;
  severity: IncidentSeverity;
  status: IncidentStatus;
  affectedModule: string | null;
  affectedTenantCount: number;
  occurrenceCount: number;
  firstOccurrenceAt: string;
  lastOccurrenceAt: string;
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
  occurrences: IncidentOccurrence[];
  notes: IncidentNote[];
  affectedTenants: AffectedTenant[];
  stackTrace: string | null;    // null if caller lacks diagnostics permission
}

export interface IncidentOccurrence {
  id: string;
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

// libs/monitoring/data-access/models/health.model.ts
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
```

---

## 5. MonitoringApiService

```typescript
// libs/monitoring/data-access/services/monitoring-api.service.ts
@Injectable({ providedIn: 'root' })
export class MonitoringApiService {
  private http = inject(HttpClient);
  private base = '/api/monitoring';

  getIncidents(filters: IncidentFilters): Observable<PagedResult<IncidentSummary>> {
    const params = this.buildParams(filters);
    return this.http.get<PagedResult<IncidentSummary>>(`${this.base}/incidents`, { params });
  }

  getIncidentDetail(id: string): Observable<IncidentDetail> {
    return this.http.get<IncidentDetail>(`${this.base}/incidents/${id}`);
  }

  acknowledgeIncident(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/incidents/${id}/acknowledge`, {});
  }

  assignIncident(id: string, assignedTo: string): Observable<void> {
    return this.http.post<void>(`${this.base}/incidents/${id}/assign`, { assignedTo });
  }

  resolveIncident(id: string, resolutionNote?: string): Observable<void> {
    return this.http.post<void>(`${this.base}/incidents/${id}/resolve`, { resolutionNote });
  }

  reopenIncident(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/incidents/${id}/reopen`, {});
  }

  addNote(id: string, content: string): Observable<void> {
    return this.http.post<void>(`${this.base}/incidents/${id}/notes`, { content });
  }

  getHealthSummary(): Observable<SystemHealthSummary> {
    return this.http.get<SystemHealthSummary>(`${this.base}/health/summary`);
  }

  getTenantHealth(): Observable<TenantHealth[]> {
    return this.http.get<TenantHealth[]>(`${this.base}/health/tenants`);
  }

  getAlertThresholds(): Observable<AlertThreshold[]> {
    return this.http.get<AlertThreshold[]>(`${this.base}/thresholds`);
  }

  updateAlertThreshold(id: string, dto: Partial<AlertThreshold>): Observable<void> {
    return this.http.put<void>(`${this.base}/thresholds/${id}`, dto);
  }

  private buildParams(filters: IncidentFilters): HttpParams {
    let params = new HttpParams()
      .set('page', filters.page)
      .set('pageSize', filters.pageSize);
    if (filters.scope)         params = params.set('scope', filters.scope);
    if (filters.module)        params = params.set('module', filters.module);
    if (filters.tenantId)      params = params.set('tenantId', filters.tenantId);
    if (filters.fromDate)      params = params.set('fromDate', filters.fromDate);
    if (filters.toDate)        params = params.set('toDate', filters.toDate);
    if (filters.search)        params = params.set('search', filters.search);
    if (filters.sortBy)        params = params.set('sortBy', filters.sortBy);
    if (filters.sortDirection) params = params.set('sortDirection', filters.sortDirection);
    filters.severity?.forEach(s => params = params.append('severity', s));
    filters.status?.forEach(s   => params = params.append('status', s));
    return params;
  }
}
```

---

## 6. Monitoring Store (Angular Signals)

```typescript
// libs/monitoring/data-access/store/monitoring.store.ts
@Injectable({ providedIn: 'root' })
export class MonitoringStore {
  private api = inject(MonitoringApiService);

  // State signals
  incidents         = signal<IncidentSummary[]>([]);
  totalIncidents    = signal<number>(0);
  selectedIncident  = signal<IncidentDetail | null>(null);
  healthSummary     = signal<SystemHealthSummary | null>(null);
  tenantHealth      = signal<TenantHealth[]>([]);
  loading           = signal<boolean>(false);
  error             = signal<string | null>(null);

  // Derived (computed)
  criticalCount    = computed(() =>
    this.incidents().filter(i => i.severity === 'Critical').length);
  unacknowledgedCount = computed(() =>
    this.incidents().filter(i => i.status === 'New').length);
  platformStatus   = computed(() =>
    this.healthSummary()?.overallStatus ?? 'Unknown');

  loadIncidents(filters: IncidentFilters): void {
    this.loading.set(true);
    this.api.getIncidents(filters).pipe(
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: result => {
        this.incidents.set(result.items);
        this.totalIncidents.set(result.totalCount);
        this.error.set(null);
      },
      error: err => this.error.set(err.message)
    });
  }

  loadHealthSummary(): void {
    this.api.getHealthSummary().subscribe(summary => this.healthSummary.set(summary));
  }

  loadTenantHealth(): void {
    this.api.getTenantHealth().subscribe(tenants => this.tenantHealth.set(tenants));
  }

  acknowledgeIncident(id: string): void {
    this.api.acknowledgeIncident(id).subscribe(() => {
      this.incidents.update(list =>
        list.map(i => i.id === id ? { ...i, status: 'Acknowledged' as IncidentStatus } : i)
      );
    });
  }
}
```

---

## 7. Shared UI Components

### 7.1 IncidentScopeBadgeComponent

```typescript
// libs/monitoring/ui/components/incident-scope-badge/incident-scope-badge.component.ts
@Component({
  selector: 'mon-scope-badge',
  standalone: true,
  template: `
    <span class="badge" [ngClass]="badgeClass()">{{ label() }}</span>
  `,
  styles: [`
    .badge { padding: 2px 8px; border-radius: 12px; font-size: 11px; font-weight: 600; }
    .tenant   { background: #DBEAFE; color: #1E40AF; }
    .multi    { background: #FEF3C7; color: #92400E; }
    .platform { background: #FEE2E2; color: #991B1B; }
  `]
})
export class IncidentScopeBadgeComponent {
  scope = input.required<IncidentScope>();
  label    = computed(() => ({ TenantSpecific: 'Tenant', MultiTenant: 'Multi-Tenant', Platform: 'Platform' }[this.scope()]));
  badgeClass = computed(() => ({ TenantSpecific: 'tenant', MultiTenant: 'multi', Platform: 'platform' }[this.scope()]));
}
```

### 7.2 IncidentSeverityBadgeComponent

```typescript
@Component({
  selector: 'mon-severity-badge',
  standalone: true,
  template: `<span class="badge" [ngClass]="cssClass()">{{ severity() }}</span>`,
  // Colors: Critical=red, High=orange, Medium=yellow, Low=blue, Informational=grey
})
export class IncidentSeverityBadgeComponent {
  severity  = input.required<IncidentSeverity>();
  cssClass = computed(() => ({
    Critical: 'sev-critical', High: 'sev-high', Medium: 'sev-medium',
    Low: 'sev-low', Informational: 'sev-info'
  }[this.severity()]));
}
```

### 7.3 PlatformStatusBannerComponent

```typescript
@Component({
  selector: 'mon-platform-status-banner',
  standalone: true,
  template: `
    <div class="banner" [ngClass]="bannerClass()">
      <span class="status-dot"></span>
      <strong>{{ statusLabel() }}</strong>
      <span class="sub">Last checked: {{ lastChecked() | date:'medium' }}</span>
    </div>
  `
})
export class PlatformStatusBannerComponent {
  status      = input.required<HealthStatus>();
  lastChecked = input<string | null>(null);
  statusLabel = computed(() => ({
    Healthy: 'All Systems Operational',
    Degraded: 'Degraded Performance Detected',
    Unhealthy: 'Service Disruption',
    Unknown: 'Status Unknown'
  }[this.status()]));
  bannerClass = computed(() => ({
    Healthy: 'banner-healthy', Degraded: 'banner-degraded',
    Unhealthy: 'banner-unhealthy', Unknown: 'banner-unknown'
  }[this.status()]));
}
```

### 7.4 HealthStatusCardComponent

```typescript
@Component({
  selector: 'mon-health-card',
  standalone: true,
  inputs: ['title', 'status', 'metric', 'subtitle', 'lastChecked'],
  template: `
    <div class="health-card">
      <div class="card-header">
        <span class="card-title">{{ title }}</span>
        <span class="status-dot" [ngClass]="'dot-' + status.toLowerCase()"></span>
      </div>
      <div class="metric">{{ metric }}</div>
      <div class="subtitle">{{ subtitle }}</div>
      <div class="last-checked">{{ lastChecked | date:'shortTime' }}</div>
    </div>
  `
})
export class HealthStatusCardComponent {
  title       = input.required<string>();
  status      = input.required<HealthStatus>();
  metric      = input<string>('');
  subtitle    = input<string>('');
  lastChecked = input<string | null>(null);
}
```

---

## 8. Incident List Page Layout

```typescript
// apps/platform-console/src/app/pages/system-health/incident-list/incident-list.component.ts
@Component({
  selector: 'platform-incident-list',
  standalone: true,
  template: `
    <page-header title="Incidents" [subtitle]="subtitle()">
      <mon-scope-badge [scope]="'Platform'" />
    </page-header>

    <!-- Stats bar -->
    <div class="stats-bar">
      <div class="stat">
        <span class="stat-value">{{ store.totalIncidents() }}</span>
        <span class="stat-label">Total</span>
      </div>
      <div class="stat critical">
        <span class="stat-value">{{ store.criticalCount() }}</span>
        <span class="stat-label">Critical</span>
      </div>
      <div class="stat">
        <span class="stat-value">{{ store.unacknowledgedCount() }}</span>
        <span class="stat-label">Unacknowledged</span>
      </div>
    </div>

    <!-- Filter panel -->
    <incident-filter-panel
      [filters]="currentFilters()"
      (filtersChange)="onFiltersChange($event)"
    />

    <!-- Table -->
    <data-table
      [data]="store.incidents()"
      [loading]="store.loading()"
      [columns]="columns"
      [totalCount]="store.totalIncidents()"
      [pageSize]="currentFilters().pageSize"
      (pageChange)="onPageChange($event)"
      (sortChange)="onSortChange($event)"
      (rowClick)="onRowClick($event)"
    />
  `
})
export class IncidentListComponent {
  store = inject(MonitoringStore);
  router = inject(Router);
  route = inject(ActivatedRoute);

  currentFilters = signal<IncidentFilters>({
    page: 1, pageSize: 20
  });

  subtitle = computed(() =>
    `${this.store.totalIncidents()} incidents found`);

  columns: TableColumn[] = [
    { key: 'incidentNumber', label: '#', sortable: true,
      template: (row: IncidentSummary) => `INC-${String(row.incidentNumber).padStart(4, '0')}` },
    { key: 'title', label: 'Title', sortable: true },
    { key: 'scope', label: 'Scope',
      cellComponent: IncidentScopeBadgeComponent },
    { key: 'severity', label: 'Severity',
      cellComponent: IncidentSeverityBadgeComponent },
    { key: 'status', label: 'Status',
      cellComponent: IncidentStatusBadgeComponent },
    { key: 'affectedModule', label: 'Module' },
    { key: 'affectedTenantCount', label: 'Tenants', sortable: true },
    { key: 'lastOccurrenceAt', label: 'Last Seen', sortable: true,
      template: (row: IncidentSummary) => row.lastOccurrenceAt },
    { key: 'occurrenceCount', label: 'Count', sortable: true }
  ];

  ngOnInit(): void {
    // Restore filters from query params
    this.route.queryParams.pipe(take(1)).subscribe(params => {
      if (params['tenantId']) {
        this.currentFilters.update(f => ({ ...f, tenantId: params['tenantId'] }));
      }
    });
    this.loadIncidents();
  }

  onFiltersChange(filters: Partial<IncidentFilters>): void {
    this.currentFilters.update(f => ({ ...f, ...filters, page: 1 }));
    this.loadIncidents();
  }

  onPageChange(page: number): void {
    this.currentFilters.update(f => ({ ...f, page }));
    this.loadIncidents();
  }

  onRowClick(incident: IncidentSummary): void {
    this.router.navigate(['/system-health/incidents', incident.id]);
  }

  private loadIncidents(): void {
    this.store.loadIncidents(this.currentFilters());
  }
}
```

---

## 9. Incident Detail — Tab Structure

```typescript
// Tab definitions for IncidentDetailComponent
readonly tabs = [
  { id: 'overview',        label: 'Overview' },
  { id: 'timeline',        label: 'Timeline' },
  { id: 'diagnostics',     label: 'Diagnostics' },
  { id: 'recommendations', label: 'Recommendations' },
  { id: 'notes',           label: 'Notes' }
];

// Active incident actions (computed from status)
availableActions = computed(() => {
  const status = this.incident()?.status;
  return {
    canAcknowledge:  status === 'New',
    canAssign:       status !== 'Resolved',
    canInvestigate:  status === 'Acknowledged',
    canResolve:      status === 'Investigating' || status === 'InProgress',
    canReopen:       status === 'Resolved'
  };
});
```

---

## 10. Recommendation Card Template

```html
<!-- libs/monitoring/ui/components/recommendation-card/recommendation-card.component.html -->
<div class="recommendation-card" [ngClass]="'type-' + type()">
  <div class="card-header">
    <mat-icon>{{ type() === 'emergency' ? 'bolt' : 'build' }}</mat-icon>
    <h4>{{ type() === 'emergency' ? 'Emergency Resolution' : 'Permanent Resolution' }}</h4>
  </div>
  <div class="card-body">
    <p>{{ recommendation() }}</p>
  </div>
  <div class="card-footer" *ngIf="riskNote()">
    <mat-icon class="warn">warning</mat-icon>
    <span>{{ riskNote() }}</span>
  </div>
</div>
```

---

## 11. Auto-refresh Pattern

All monitoring pages use this pattern for live updates:

```typescript
// In SystemHealthOverviewComponent
private destroy$ = new Subject<void>();

ngOnInit(): void {
  this.loadData();
  interval(30_000)                       // 30s refresh
    .pipe(takeUntil(this.destroy$))
    .subscribe(() => this.loadData());
}

ngOnDestroy(): void {
  this.destroy$.next();
  this.destroy$.complete();
}
```

---

## 12. Sidebar Integration

```typescript
// Add to platform-console sidebar nav items
{
  icon: 'monitor_heart',
  label: 'System Health',
  route: '/system-health',
  permission: 'monitoring.health.view',
  statusDot: true,            // shows colored dot driven by overallStatus signal
  statusSignal: monitoringStore.platformStatus
}
```

The status dot turns:
- Green when `platformStatus() === 'Healthy'`
- Amber when `platformStatus() === 'Degraded'`
- Red when `platformStatus() === 'Unhealthy'`

---

## 13. Design Consistency Rules

- Use existing `PageHeaderComponent`, `DataTableComponent`, `StatusBadgeComponent` from `libs/shared/ui`
- Use Angular Material `MatTabsModule`, `MatDialogModule`, `MatChipsModule` already installed
- Follow existing color tokens: danger=`#DC2626`, warning=`#D97706`, success=`#16A34A`, info=`#2563EB`
- All pages use the standard `platform-console` layout (sidebar + main content area)
- Do not introduce any new CSS frameworks or component libraries
- Loading states use existing `SkeletonLoaderComponent` from shared UI

---

## 14. No Tenant-Side Visibility

This feature is **exclusively** in `platform-console`. The tenant `web` app has no access to monitoring data. Do not add monitoring routes, components, or API calls to the `web` app.

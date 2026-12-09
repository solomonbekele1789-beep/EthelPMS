import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import {
  IncidentFilters,
  IncidentScope,
  IncidentSeverity,
  IncidentStatus,
  IncidentSummary,
  MonitoringStore,
} from '@ethelpms/monitoring/data-access';
import {
  IncidentScopeBadgeComponent,
  IncidentSeverityBadgeComponent,
  IncidentStatusBadgeComponent,
} from '@ethelpms/monitoring/ui';

@Component({
  selector: 'mon-incident-list',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    MatCardModule,
    MatTableModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    IncidentScopeBadgeComponent,
    IncidentSeverityBadgeComponent,
    IncidentStatusBadgeComponent,
  ],
  template: `
    <div class="page">
      <div class="page-header">
        <h1>Incidents</h1>
        <div class="stats-inline">
          <span>Total: <strong>{{ store.totalIncidents() }}</strong></span>
          <span>Critical: <strong class="crit">{{ pageCriticalCount() }}</strong></span>
          <span>Unacknowledged: <strong>{{ pageUnackCount() }}</strong></span>
        </div>
      </div>

      <mat-card class="filter-card">
        <div class="filter-row">
          <mat-form-field appearance="outline">
            <mat-label>Search</mat-label>
            <input matInput [(ngModel)]="search" (keyup.enter)="applyFilters()" placeholder="Title, error, module..." />
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Scope</mat-label>
            <mat-select [(ngModel)]="scope" (selectionChange)="applyFilters()">
              <mat-option [value]="undefined">All</mat-option>
              <mat-option value="TenantSpecific">Tenant-Specific</mat-option>
              <mat-option value="MultiTenant">Multi-Tenant</mat-option>
              <mat-option value="Platform">Platform-Wide</mat-option>
            </mat-select>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Severity</mat-label>
            <mat-select [(ngModel)]="severities" multiple (selectionChange)="applyFilters()">
              @for (s of allSeverities; track s) {
                <mat-option [value]="s">{{ s }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Status</mat-label>
            <mat-select [(ngModel)]="statuses" multiple (selectionChange)="applyFilters()">
              @for (st of allStatuses; track st) {
                <mat-option [value]="st">{{ st }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Module</mat-label>
            <input matInput [(ngModel)]="module" (keyup.enter)="applyFilters()" placeholder="e.g. FundAccounting" />
          </mat-form-field>

          <div class="filter-actions">
            <button mat-flat-button color="primary" (click)="applyFilters()">Filter</button>
            <button mat-stroked-button (click)="clearFilters()">Clear</button>
          </div>
        </div>
      </mat-card>

      <mat-card class="table-card">
        <table mat-table [dataSource]="store.incidents()" class="full-width">
          <ng-container matColumnDef="incidentNumber">
            <th mat-header-cell *matHeaderCellDef>#</th>
            <td mat-cell *matCellDef="let row"><strong>INC-{{ row.incidentNumber }}</strong></td>
          </ng-container>

          <ng-container matColumnDef="title">
            <th mat-header-cell *matHeaderCellDef>Title</th>
            <td mat-cell *matCellDef="let row">{{ row.title }}</td>
          </ng-container>

          <ng-container matColumnDef="scope">
            <th mat-header-cell *matHeaderCellDef>Scope</th>
            <td mat-cell *matCellDef="let row">
              <mon-incident-scope-badge [scope]="row.scope" />
            </td>
          </ng-container>

          <ng-container matColumnDef="severity">
            <th mat-header-cell *matHeaderCellDef>Severity</th>
            <td mat-cell *matCellDef="let row">
              <mon-incident-severity-badge [severity]="row.severity" />
            </td>
          </ng-container>

          <ng-container matColumnDef="status">
            <th mat-header-cell *matHeaderCellDef>Status</th>
            <td mat-cell *matCellDef="let row">
              <mon-incident-status-badge [status]="row.status" />
            </td>
          </ng-container>

          <ng-container matColumnDef="module">
            <th mat-header-cell *matHeaderCellDef>Module</th>
            <td mat-cell *matCellDef="let row">{{ row.affectedModule || '—' }}</td>
          </ng-container>

          <ng-container matColumnDef="tenants">
            <th mat-header-cell *matHeaderCellDef>Tenants</th>
            <td mat-cell *matCellDef="let row">{{ row.affectedTenantCount }}</td>
          </ng-container>

          <ng-container matColumnDef="occurrences">
            <th mat-header-cell *matHeaderCellDef>Count</th>
            <td mat-cell *matCellDef="let row">{{ row.occurrenceCount }}</td>
          </ng-container>

          <ng-container matColumnDef="lastSeen">
            <th mat-header-cell *matHeaderCellDef>Last Seen</th>
            <td mat-cell *matCellDef="let row">{{ row.lastOccurrenceAt | date: 'short' }}</td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef>Quick Actions</th>
            <td mat-cell *matCellDef="let row" (click)="$event.stopPropagation()">
              @if (row.status === 'New') {
                <button mat-button color="primary" (click)="acknowledge(row)">Acknowledge</button>
              }
              @if (row.status === 'Investigating' || row.status === 'InProgress') {
                <button mat-button color="accent" (click)="resolve(row)">Resolve</button>
              }
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
          <tr
            mat-row
            *matRowDef="let row; columns: displayedColumns"
            class="clickable-row"
            (click)="openDetail(row)"
          ></tr>
        </table>

        <mat-paginator
          [length]="store.totalIncidents()"
          [pageIndex]="page() - 1"
          [pageSize]="pageSize()"
          [pageSizeOptions]="[20, 50, 100]"
          (page)="onPage($event)"
        />
      </mat-card>
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 16px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
    .page-header h1 { margin: 0; font-size: 24px; }
    .stats-inline { display: flex; gap: 16px; font-size: 13px; color: #475569; }
    .crit { color: #dc2626; }
    .filter-card { padding: 16px; }
    .filter-row { display: flex; flex-wrap: wrap; gap: 12px; align-items: center; }
    .filter-actions { display: flex; gap: 8px; margin-bottom: 18px; }
    .table-card { overflow-x: auto; }
    .full-width { width: 100%; }
    .clickable-row { cursor: pointer; }
    .clickable-row:hover { background: rgba(124, 58, 237, 0.05); }
  `],
})
export default class IncidentListComponent implements OnInit {
  readonly store = inject(MonitoringStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly displayedColumns = [
    'incidentNumber',
    'title',
    'scope',
    'severity',
    'status',
    'module',
    'tenants',
    'occurrences',
    'lastSeen',
    'actions',
  ];

  readonly allSeverities: IncidentSeverity[] = ['Critical', 'High', 'Medium', 'Low', 'Informational'];
  readonly allStatuses: IncidentStatus[] = ['New', 'Acknowledged', 'Investigating', 'InProgress', 'Resolved', 'Reopened'];

  search = '';
  scope: IncidentScope | undefined;
  severities: IncidentSeverity[] = [];
  statuses: IncidentStatus[] = [];
  module = '';
  tenantId: string | undefined;

  readonly page = signal(1);
  readonly pageSize = signal(20);

  readonly pageCriticalCount = computed(
    () => this.store.incidents().filter((i) => i.severity === 'Critical').length
  );
  readonly pageUnackCount = computed(
    () => this.store.incidents().filter((i) => i.status === 'New').length
  );

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.tenantId = params.get('tenantId') ?? undefined;
      this.load();
    });
  }

  applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  clearFilters(): void {
    this.search = '';
    this.scope = undefined;
    this.severities = [];
    this.statuses = [];
    this.module = '';
    this.tenantId = undefined;
    this.page.set(1);
    this.load();
  }

  onPage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  openDetail(row: IncidentSummary): void {
    this.router.navigate(['/system-health/incidents', row.id]);
  }

  acknowledge(row: IncidentSummary): void {
    this.store.acknowledgeIncident(row.id);
  }

  resolve(row: IncidentSummary): void {
    this.store.resolveIncident(row.id);
  }

  private load(): void {
    const filters: IncidentFilters = {
      scope: this.scope,
      severity: this.severities.length ? this.severities : undefined,
      status: this.statuses.length ? this.statuses : undefined,
      module: this.module.trim() || undefined,
      tenantId: this.tenantId,
      search: this.search.trim() || undefined,
      page: this.page(),
      pageSize: this.pageSize(),
      sortBy: 'lastOccurrenceAt',
      sortDirection: 'desc',
    };
    this.store.loadIncidents(filters);
  }
}

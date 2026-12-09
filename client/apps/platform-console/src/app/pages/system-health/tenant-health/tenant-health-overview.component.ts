import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MonitoringStore, TenantHealth } from '@ethelpms/monitoring/data-access';

type StatusFilter = 'All' | 'Healthy' | 'Warning' | 'Incident' | 'Critical';
type SortMode = 'status' | 'incidents' | 'name';

@Component({
  selector: 'mon-tenant-health-overview',
  standalone: true,
  imports: [
    DatePipe,
    MatCardModule,
    MatButtonModule,
    MatChipsModule,
    MatFormFieldModule,
    MatSelectModule,
  ],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Tenant Health Overview</h1>
          <p class="subtitle">
            {{ store.tenantHealth().length }} total tenants ·
            {{ unhealthyCount() }} with active issues
          </p>
        </div>
        <mat-form-field appearance="outline" class="sort-field">
          <mat-label>Sort by</mat-label>
          <mat-select [value]="sortMode()" (selectionChange)="sortMode.set($event.value)">
            <mat-option value="status">Worst status first</mat-option>
            <mat-option value="incidents">Most incidents</mat-option>
            <mat-option value="name">Alphabetical</mat-option>
          </mat-select>
        </mat-form-field>
      </div>

      <div class="filter-bar">
        @for (st of statuses; track st) {
          <button
            mat-stroked-button
            [color]="statusFilter() === st ? 'primary' : undefined"
            [class.active-chip]="statusFilter() === st"
            (click)="statusFilter.set(st)"
          >
            {{ st }}
          </button>
        }
      </div>

      @if (filteredTenants().length === 0) {
        <mat-card class="empty-card">
          <h3>All matching tenants are healthy</h3>
          <p>No tenants match the selected status filter.</p>
        </mat-card>
      } @else {
        <div class="tenant-grid">
          @for (tenant of filteredTenants(); track tenant.tenantId) {
            <mat-card class="tenant-card" (click)="openTenantIncidents(tenant)">
              <div class="card-top">
                <strong>{{ tenant.tenantName }}</strong>
                <span class="plan-badge">{{ tenant.plan }}</span>
              </div>
              <div class="card-mid">
                <span class="status-pill" [class]="'st-' + tenant.status.toLowerCase()">
                  {{ tenant.status }}
                </span>
                <span class="count">{{ tenant.activeIncidentCount }} active incident(s)</span>
              </div>
              <div class="card-footer">
                @if (tenant.lastActivityAt) {
                  Last incident: {{ tenant.lastActivityAt | date: 'short' }}
                } @else {
                  No active incidents
                }
              </div>
            </mat-card>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 16px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
    .page-header h1 { margin: 0; font-size: 24px; }
    .subtitle { margin: 4px 0 0; color: #64748b; font-size: 13px; }
    .sort-field { width: 200px; }
    .filter-bar { display: flex; gap: 8px; flex-wrap: wrap; }
    .active-chip { background: rgba(124, 58, 237, 0.12); font-weight: 600; }
    .tenant-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 16px; }
    .tenant-card { padding: 16px; cursor: pointer; display: flex; flex-direction: column; gap: 10px; transition: box-shadow 0.15s; }
    .tenant-card:hover { box-shadow: 0 4px 12px rgba(0, 0, 0, 0.12); }
    .card-top { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
    .plan-badge { font-size: 11px; padding: 2px 8px; border-radius: 10px; background: #e2e8f0; color: #334155; }
    .card-mid { display: flex; justify-content: space-between; align-items: center; }
    .status-pill { padding: 2px 10px; border-radius: 12px; font-size: 12px; font-weight: 600; }
    .st-healthy { background: #d1fae5; color: #065f46; }
    .st-warning { background: #fef3c7; color: #92400e; }
    .st-incident { background: #ffedd5; color: #9a3412; }
    .st-critical { background: #fee2e2; color: #991b1b; }
    .count { font-size: 13px; color: #475569; }
    .card-footer { font-size: 12px; color: #64748b; }
    .empty-card { padding: 32px; text-align: center; color: #64748b; }
  `],
})
export default class TenantHealthOverviewComponent implements OnInit {
  readonly store = inject(MonitoringStore);
  private readonly router = inject(Router);

  readonly statuses: StatusFilter[] = ['All', 'Critical', 'Incident', 'Warning', 'Healthy'];
  readonly statusFilter = signal<StatusFilter>('All');
  readonly sortMode = signal<SortMode>('status');

  readonly unhealthyCount = computed(
    () => this.store.tenantHealth().filter((t) => t.status !== 'Healthy').length
  );

  readonly filteredTenants = computed(() => {
    const filter = this.statusFilter();
    const sort = this.sortMode();
    let list = [...this.store.tenantHealth()];

    if (filter !== 'All') {
      list = list.filter((t) => t.status === filter);
    }

    const rank = (s: TenantHealth['status']) =>
      s === 'Critical' ? 3 : s === 'Incident' ? 2 : s === 'Warning' ? 1 : 0;

    if (sort === 'status') {
      list.sort((a, b) => rank(b.status) - rank(a.status) || b.activeIncidentCount - a.activeIncidentCount);
    } else if (sort === 'incidents') {
      list.sort((a, b) => b.activeIncidentCount - a.activeIncidentCount);
    } else {
      list.sort((a, b) => a.tenantName.localeCompare(b.tenantName));
    }

    return list;
  });

  ngOnInit(): void {
    this.store.loadTenantHealth();
  }

  openTenantIncidents(tenant: TenantHealth): void {
    this.router.navigate(['/system-health/incidents'], {
      queryParams: { tenantId: tenant.tenantId },
    });
  }
}

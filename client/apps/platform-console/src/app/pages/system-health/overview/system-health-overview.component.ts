import { Component, DestroyRef, OnInit, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MonitoringStore, HealthCheckResult } from '@ethelpms/monitoring/data-access';
import {
  HealthStatusCardComponent,
  IncidentScopeBadgeComponent,
  IncidentSeverityBadgeComponent,
  PlatformStatusBannerComponent,
} from '@ethelpms/monitoring/ui';

@Component({
  selector: 'mon-system-health-overview',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    PlatformStatusBannerComponent,
    HealthStatusCardComponent,
    IncidentScopeBadgeComponent,
    IncidentSeverityBadgeComponent,
  ],
  template: `
    <div class="page">
      <div class="page-header">
        <h1>System Health Overview</h1>
        <div class="header-actions">
          <a mat-stroked-button routerLink="/system-health/tenants">Tenant Health</a>
          <a mat-stroked-button routerLink="/system-health/platform">Platform View</a>
          <a mat-flat-button color="primary" routerLink="/system-health/incidents">All Incidents</a>
        </div>
      </div>

      <mon-platform-status-banner
        [status]="store.platformStatus()"
        [lastCheckedAt]="summary()?.lastCheckedAt ?? null"
        (refresh)="refresh()"
      />

      <div class="stats-grid">
        <mat-card class="stat-card">
          <span class="stat-label">Active Critical Incidents</span>
          <span class="stat-value critical">{{ summary()?.activeCriticalIncidents ?? 0 }}</span>
        </mat-card>
        <mat-card class="stat-card">
          <span class="stat-label">Active Warnings</span>
          <span class="stat-value warning">{{ summary()?.activeWarnings ?? 0 }}</span>
        </mat-card>
        <mat-card class="stat-card">
          <span class="stat-label">Affected Tenants</span>
          <span class="stat-value">{{ summary()?.affectedTenantCount ?? 0 }}</span>
        </mat-card>
        <mat-card class="stat-card">
          <span class="stat-label">Unacknowledged</span>
          <span class="stat-value">{{ summary()?.unacknowledgedCount ?? 0 }}</span>
        </mat-card>
      </div>

      <section>
        <h2>Infrastructure &amp; Services</h2>
        <div class="checks-grid">
          @for (check of healthCards(); track check.checkName) {
            <mon-health-status-card
              [title]="check.checkName"
              [status]="check.status"
              [metric]="check.durationMs + ' ms'"
              [subtitle]="check.description"
              [lastChecked]="check.checkedAt"
            />
          }
        </div>
      </section>

      <div class="widgets-grid">
        <mat-card class="widget-card">
          <div class="widget-header">
            <h3>Recent Open Incidents</h3>
            <a mat-button routerLink="/system-health/incidents">View all</a>
          </div>
          @if (recentIncidents().length === 0) {
            <p class="empty">No open incidents.</p>
          } @else {
            @for (inc of recentIncidents(); track inc.id) {
              <a class="inc-row" [routerLink]="['/system-health/incidents', inc.id]">
                <div class="inc-main">
                  <strong>INC-{{ inc.incidentNumber }}</strong>
                  <span>{{ inc.title }}</span>
                </div>
                <div class="inc-badges">
                  <mon-incident-scope-badge [scope]="inc.scope" />
                  <mon-incident-severity-badge [severity]="inc.severity" />
                  <span class="time">{{ inc.lastOccurrenceAt | date: 'shortTime' }}</span>
                </div>
              </a>
            }
          }
        </mat-card>

        <mat-card class="widget-card">
          <div class="widget-header">
            <h3>Active Warnings</h3>
            <a mat-button routerLink="/system-health/settings/thresholds">Thresholds</a>
          </div>
          @if (activeWarnings().length === 0) {
            <p class="empty">No active warnings.</p>
          } @else {
            @for (inc of activeWarnings(); track inc.id) {
              <a class="inc-row" [routerLink]="['/system-health/incidents', inc.id]">
                <div class="inc-main">
                  <strong>INC-{{ inc.incidentNumber }}</strong>
                  <span>{{ inc.title }}</span>
                </div>
                <div class="inc-badges">
                  <mon-incident-severity-badge [severity]="inc.severity" />
                  <span class="time">{{ inc.occurrenceCount }}x</span>
                </div>
              </a>
            }
          }
        </mat-card>
      </div>
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
    .page-header h1 { margin: 0; font-size: 24px; }
    .header-actions { display: flex; gap: 8px; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 16px; }
    .stat-card { padding: 16px; display: flex; flex-direction: column; gap: 6px; }
    .stat-label { font-size: 12px; color: #64748b; }
    .stat-value { font-size: 28px; font-weight: 700; }
    .stat-value.critical { color: #dc2626; }
    .stat-value.warning { color: #d97706; }
    .checks-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 16px; }
    .widgets-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(360px, 1fr)); gap: 16px; }
    .widget-card { padding: 16px; }
    .widget-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
    .widget-header h3 { margin: 0; }
    .inc-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      padding: 10px 8px;
      border-bottom: 1px solid #e2e8f0;
      text-decoration: none;
      color: inherit;
    }
    .inc-row:hover { background: rgba(124, 58, 237, 0.05); }
    .inc-main { display: flex; gap: 8px; align-items: center; overflow: hidden; }
    .inc-badges { display: flex; gap: 6px; align-items: center; flex-shrink: 0; }
    .time { font-size: 11px; color: #64748b; }
    .empty { color: #64748b; font-size: 14px; }
  `],
})
export default class SystemHealthOverviewComponent implements OnInit {
  readonly store = inject(MonitoringStore);
  private readonly destroyRef = inject(DestroyRef);

  readonly summary = computed(() => this.store.healthSummary());
  readonly recentIncidents = computed(() => this.store.dashboard()?.recentIncidents ?? []);
  readonly activeWarnings = computed(() => this.store.dashboard()?.activeWarnings ?? []);

  readonly healthCards = computed<HealthCheckResult[]>(() => {
    const checks = this.summary()?.checks ?? [];
    if (checks.length > 0) return checks;
    return [
      { checkName: 'Backend API', checkType: 'Api', status: 'Healthy', description: 'Operational', durationMs: 0, checkedAt: new Date().toISOString() },
      { checkName: 'Database', checkType: 'Database', status: 'Unknown', description: 'Awaiting first poll', durationMs: 0, checkedAt: new Date().toISOString() },
      { checkName: 'Disk Space', checkType: 'Infrastructure', status: 'Unknown', description: 'Awaiting first poll', durationMs: 0, checkedAt: new Date().toISOString() },
      { checkName: 'Memory', checkType: 'Infrastructure', status: 'Unknown', description: 'Awaiting first poll', durationMs: 0, checkedAt: new Date().toISOString() },
    ];
  });

  ngOnInit(): void {
    this.refresh();
    interval(30_000)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  refresh(): void {
    this.store.loadPlatformDashboard();
  }
}

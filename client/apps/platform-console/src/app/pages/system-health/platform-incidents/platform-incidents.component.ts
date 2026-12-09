import { Component, OnInit, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatButtonModule } from '@angular/material/button';
import { MonitoringStore } from '@ethelpms/monitoring/data-access';
import {
  IncidentScopeBadgeComponent,
  IncidentSeverityBadgeComponent,
  IncidentStatusBadgeComponent,
} from '@ethelpms/monitoring/ui';

@Component({
  selector: 'mon-platform-incidents',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    MatCardModule,
    MatExpansionModule,
    MatButtonModule,
    IncidentScopeBadgeComponent,
    IncidentSeverityBadgeComponent,
    IncidentStatusBadgeComponent,
  ],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Platform &amp; Multi-Tenant Incidents</h1>
          <p class="subtitle">
            Total affected tenant occurrences across open incidents:
            <strong>{{ totalAffectedTenants() }}</strong>
          </p>
        </div>
        <a mat-stroked-button routerLink="/system-health/incidents">All Incidents</a>
      </div>

      <section>
        <h2>Platform-Wide Incidents</h2>
        @if (platformIncidents().length === 0) {
          <mat-card class="empty-card">No active platform-wide incidents.</mat-card>
        } @else {
          <div class="platform-grid">
            @for (inc of platformIncidents(); track inc.id) {
              <mat-card class="platform-card">
                <div class="row-top">
                  <strong>INC-{{ inc.incidentNumber }} — {{ inc.title }}</strong>
                  <mon-incident-severity-badge [severity]="inc.severity" />
                </div>
                <div class="row-meta">
                  <mon-incident-status-badge [status]="inc.status" />
                  <span>Module: {{ inc.affectedModule || 'Platform' }}</span>
                  <span>{{ inc.occurrenceCount }} occurrences</span>
                  <span>Last seen: {{ inc.lastOccurrenceAt | date: 'short' }}</span>
                </div>
                <a mat-button color="warn" [routerLink]="['/system-health/incidents', inc.id]">
                  Inspect Incident
                </a>
              </mat-card>
            }
          </div>
        }
      </section>

      <section>
        <h2>Multi-Tenant Incidents by Service</h2>
        @if (multiTenantGroups().length === 0) {
          <mat-card class="empty-card">No active multi-tenant incidents.</mat-card>
        } @else {
          <mat-accordion>
            @for (group of multiTenantGroups(); track group.module) {
              <mat-expansion-panel>
                <mat-expansion-panel-header>
                  <mat-panel-title><strong>{{ group.module }}</strong></mat-panel-title>
                  <mat-panel-description>
                    {{ group.incidents.length }} incident(s) · {{ group.tenantTotal }} affected tenant(s)
                  </mat-panel-description>
                </mat-expansion-panel-header>
                @for (inc of group.incidents; track inc.id) {
                  <a class="group-row" [routerLink]="['/system-health/incidents', inc.id]">
                    <div>
                      <strong>INC-{{ inc.incidentNumber }}</strong> {{ inc.title }}
                    </div>
                    <div class="group-badges">
                      <mon-incident-scope-badge [scope]="inc.scope" />
                      <mon-incident-severity-badge [severity]="inc.severity" />
                      <span>{{ inc.affectedTenantCount }} tenants</span>
                    </div>
                  </a>
                }
              </mat-expansion-panel>
            }
          </mat-accordion>
        }
      </section>
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
    .page-header h1 { margin: 0; font-size: 24px; }
    .subtitle { margin: 4px 0 0; color: #64748b; font-size: 13px; }
    .platform-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 16px; }
    .platform-card { padding: 16px; background: #fef2f2; border-left: 4px solid #dc2626; display: flex; flex-direction: column; gap: 10px; }
    .row-top { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
    .row-meta { display: flex; gap: 12px; flex-wrap: wrap; align-items: center; font-size: 12px; color: #475569; }
    .group-row { display: flex; justify-content: space-between; align-items: center; padding: 10px 4px; border-bottom: 1px solid #e2e8f0; text-decoration: none; color: inherit; }
    .group-badges { display: flex; gap: 8px; align-items: center; font-size: 12px; }
    .empty-card { padding: 20px; color: #64748b; }
  `],
})
export default class PlatformIncidentsComponent implements OnInit {
  readonly store = inject(MonitoringStore);

  readonly platformIncidents = computed(() =>
    this.store.incidents().filter((i) => i.scope === 'Platform' && i.status !== 'Resolved')
  );

  readonly multiTenantGroups = computed(() => {
    const multi = this.store
      .incidents()
      .filter((i) => i.scope === 'MultiTenant' && i.status !== 'Resolved');

    const map = new Map<string, typeof multi>();
    for (const inc of multi) {
      const key = inc.affectedModule || 'Shared Platform';
      map.set(key, [...(map.get(key) ?? []), inc]);
    }

    return Array.from(map.entries()).map(([module, incidents]) => ({
      module,
      incidents,
      tenantTotal: incidents.reduce((sum, i) => sum + i.affectedTenantCount, 0),
    }));
  });

  readonly totalAffectedTenants = computed(() =>
    this.store
      .incidents()
      .filter((i) => i.status !== 'Resolved')
      .reduce((sum, i) => sum + i.affectedTenantCount, 0)
  );

  ngOnInit(): void {
    this.store.loadIncidents({ page: 1, pageSize: 100 });
  }
}

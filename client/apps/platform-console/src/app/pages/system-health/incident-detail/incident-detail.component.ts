import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MonitoringStore } from '@ethelpms/monitoring/data-access';
import {
  IncidentScopeBadgeComponent,
  IncidentSeverityBadgeComponent,
  IncidentStatusBadgeComponent,
  IncidentTimelineComponent,
  RecommendationCardComponent,
} from '@ethelpms/monitoring/ui';

@Component({
  selector: 'mon-incident-detail',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    MatCardModule,
    MatTabsModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    IncidentScopeBadgeComponent,
    IncidentSeverityBadgeComponent,
    IncidentStatusBadgeComponent,
    IncidentTimelineComponent,
    RecommendationCardComponent,
  ],
  template: `
    <div class="page">
      <a mat-button routerLink="/system-health/incidents">
        <mat-icon>arrow_back</mat-icon> Back to Incidents
      </a>

      @if (incident(); as inc) {
        <mat-card class="header-card">
          <div class="header-top">
            <div>
              <div class="inc-number">INC-{{ inc.incidentNumber }}</div>
              <h1>{{ inc.title }}</h1>
            </div>
            <div class="badges">
              <mon-incident-scope-badge [scope]="inc.scope" />
              <mon-incident-severity-badge [severity]="inc.severity" />
              <mon-incident-status-badge [status]="inc.status" />
            </div>
          </div>

          <div class="meta-row">
            <span>First seen: <strong>{{ inc.firstOccurrenceAt | date: 'medium' }}</strong></span>
            <span>Last seen: <strong>{{ inc.lastOccurrenceAt | date: 'medium' }}</strong></span>
            <span>Occurrences: <strong>{{ inc.occurrenceCount }}</strong></span>
            <span>Affected tenants: <strong>{{ inc.affectedTenantCount }}</strong></span>
          </div>

          <div class="action-bar">
            @if (inc.status === 'New') {
              <button mat-flat-button color="primary" (click)="store.acknowledgeIncident(inc.id)">
                Acknowledge
              </button>
            }
            @if (inc.status === 'Acknowledged') {
              <button mat-flat-button color="primary" (click)="store.startInvestigation(inc.id)">
                Mark Investigating
              </button>
            }
            @if (inc.status !== 'Resolved') {
              <button mat-stroked-button (click)="showAssignPanel.set(!showAssignPanel())">
                Assign
              </button>
              <button mat-flat-button color="accent" (click)="showResolvePanel.set(!showResolvePanel())">
                Resolve
              </button>
            }
            @if (inc.status === 'Resolved') {
              <button mat-stroked-button color="warn" (click)="store.reopenIncident(inc.id)">
                Reopen
              </button>
            }
          </div>

          @if (showAssignPanel()) {
            <div class="inline-panel">
              <mat-form-field appearance="outline">
                <mat-label>Assignee User ID (GUID)</mat-label>
                <input matInput [(ngModel)]="assignUserId" placeholder="00000000-0000-0000-0000-000000000000" />
              </mat-form-field>
              <button mat-flat-button color="primary" (click)="submitAssign(inc.id)">Confirm Assign</button>
            </div>
          }

          @if (showResolvePanel()) {
            <div class="inline-panel">
              <mat-form-field appearance="outline" class="grow">
                <mat-label>Resolution note (optional)</mat-label>
                <input matInput [(ngModel)]="resolutionNote" placeholder="Root cause & fix summary" />
              </mat-form-field>
              <button mat-flat-button color="accent" (click)="submitResolve(inc.id)">Confirm Resolve</button>
            </div>
          }
        </mat-card>

        <mat-card class="tabs-card">
          <mat-tab-group>
            <mat-tab label="Overview">
              <div class="tab-body">
                <div class="kv-grid">
                  <div><label>Affected Module</label><div>{{ inc.affectedModule || '—' }}</div></div>
                  <div><label>Affected Endpoint</label><div><code>{{ inc.affectedEndpoint || '—' }}</code></div></div>
                  <div><label>Exception Type</label><div><code>{{ inc.primaryExceptionType || '—' }}</code></div></div>
                  <div><label>Error Code</label><div><code>{{ inc.primaryErrorCode || '—' }}</code></div></div>
                </div>
                <h3>Error Description</h3>
                <p>{{ inc.errorDescription || 'No description captured.' }}</p>
                <h3>Suspected Root Cause</h3>
                <p>{{ inc.suspectedRootCause || 'Suspected root cause not yet confirmed.' }}</p>
                <h3>Affected Tenants</h3>
                @if (inc.affectedTenants.length === 0) {
                  <p class="muted">No specific tenant associated (platform-level event).</p>
                } @else {
                  <div class="tenant-chips">
                    @for (t of inc.affectedTenants; track t.tenantId) {
                      <a
                        class="tenant-chip"
                        [routerLink]="['/system-health/incidents']"
                        [queryParams]="{ tenantId: t.tenantId }"
                      >
                        {{ t.tenantName }} ({{ t.occurrenceCount }})
                      </a>
                    }
                  </div>
                }
              </div>
            </mat-tab>

            <mat-tab label="Timeline ({{ inc.occurrences.length }})">
              <div class="tab-body">
                <mon-incident-timeline [occurrences]="inc.occurrences" />
              </div>
            </mat-tab>

            <mat-tab label="Diagnostics">
              <div class="tab-body">
                <div class="diag-row">
                  <span>Fingerprint: <code>{{ inc.fingerprint }}</code></span>
                  <button mat-stroked-button (click)="copyText(inc.fingerprint)">Copy</button>
                </div>
                <h3>Stack Trace</h3>
                @if (inc.stackTrace) {
                  <pre class="stack-trace">{{ inc.stackTrace }}</pre>
                } @else {
                  <p class="muted">No stack trace captured (or redacted for your role).</p>
                }
              </div>
            </mat-tab>

            <mat-tab label="Recommendations">
              <div class="tab-body rec-grid">
                <mon-recommendation-card
                  kind="emergency"
                  title="Emergency Mitigation"
                  [description]="inc.emergencyRecommendation"
                />
                <mon-recommendation-card
                  kind="permanent"
                  title="Permanent Fix"
                  [description]="inc.permanentRecommendation"
                />
              </div>
            </mat-tab>

            <mat-tab label="Notes ({{ inc.notes.length }})">
              <div class="tab-body">
                <div class="note-form">
                  <mat-form-field appearance="outline" class="grow">
                    <mat-label>Add investigation note</mat-label>
                    <textarea matInput rows="3" [(ngModel)]="newNoteContent"></textarea>
                  </mat-form-field>
                  <button mat-flat-button color="primary" [disabled]="!newNoteContent.trim()" (click)="submitNote(inc.id)">
                    Add Note
                  </button>
                </div>
                @for (note of inc.notes; track note.id) {
                  <div class="note-item">
                    <div class="note-meta">
                      <strong>{{ note.createdBy }}</strong>
                      <span>{{ note.createdAt | date: 'medium' }}</span>
                    </div>
                    <p>{{ note.content }}</p>
                  </div>
                }
              </div>
            </mat-tab>
          </mat-tab-group>
        </mat-card>
      } @else {
        <mat-card class="header-card">Loading incident...</mat-card>
      }
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 16px; }
    .header-card, .tabs-card { padding: 20px; }
    .header-top { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap; }
    .inc-number { font-size: 12px; font-weight: 700; color: #7c3aed; }
    h1 { margin: 4px 0 0; font-size: 22px; }
    .badges { display: flex; gap: 8px; }
    .meta-row { display: flex; gap: 20px; flex-wrap: wrap; margin: 14px 0; font-size: 13px; color: #475569; }
    .action-bar { display: flex; gap: 8px; flex-wrap: wrap; }
    .inline-panel { display: flex; gap: 12px; align-items: center; margin-top: 14px; }
    .grow { flex: 1; }
    .tab-body { padding: 20px 8px; }
    .kv-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 16px; margin-bottom: 16px; }
    .kv-grid label { font-size: 11px; color: #64748b; text-transform: uppercase; }
    .tenant-chips { display: flex; gap: 8px; flex-wrap: wrap; }
    .tenant-chip { padding: 4px 10px; border-radius: 14px; background: #ede9fe; color: #5b21b6; text-decoration: none; font-size: 12px; font-weight: 600; }
    .diag-row { display: flex; align-items: center; gap: 12px; margin-bottom: 16px; }
    .stack-trace { background: #0f172a; color: #e2e8f0; padding: 16px; border-radius: 8px; overflow-x: auto; font-size: 12px; line-height: 1.5; }
    .rec-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 16px; }
    .note-form { display: flex; gap: 12px; align-items: flex-start; margin-bottom: 16px; }
    .note-item { padding: 12px; border: 1px solid #e2e8f0; border-radius: 8px; margin-bottom: 10px; }
    .note-meta { display: flex; justify-content: space-between; font-size: 12px; color: #64748b; margin-bottom: 6px; }
    .muted { color: #64748b; }
  `],
})
export default class IncidentDetailComponent implements OnInit {
  readonly store = inject(MonitoringStore);
  private readonly route = inject(ActivatedRoute);

  readonly incident = computed(() => this.store.selectedIncident());
  readonly showAssignPanel = signal(false);
  readonly showResolvePanel = signal(false);

  assignUserId = '';
  resolutionNote = '';
  newNoteContent = '';

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.store.loadIncidentDetail(id);
    }
  }

  submitAssign(id: string): void {
    if (!this.assignUserId.trim()) return;
    this.store.assignIncident(id, this.assignUserId.trim());
    this.showAssignPanel.set(false);
  }

  submitResolve(id: string): void {
    this.store.resolveIncident(id, this.resolutionNote.trim() || undefined);
    this.showResolvePanel.set(false);
    this.resolutionNote = '';
  }

  submitNote(id: string): void {
    const text = this.newNoteContent.trim();
    if (!text) return;
    this.store.addNote(id, text);
    this.newNoteContent = '';
  }

  copyText(val: string): void {
    navigator.clipboard?.writeText(val);
  }
}

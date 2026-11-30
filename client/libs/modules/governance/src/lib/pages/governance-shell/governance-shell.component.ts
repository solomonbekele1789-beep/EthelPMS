import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCardModule } from '@angular/material/card';
import { GovernanceService } from '../../services/governance.service';
import { GovernanceSummaryDto } from '../../models/governance.model';

@Component({
  selector: 'governance-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, MatTabsModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="gov-page">
      <div class="gov-header">
        <h1>Governance &amp; ACSO Compliance</h1>
        <p class="gov-subtitle">Board members, General Assembly meetings, resolutions, organizational policies, and ACSO statutory filing calendar.</p>
      </div>

      @if (summary(); as s) {
        <div class="gov-kpi-row">
          <mat-card class="gov-kpi"><div class="lbl">Active Board</div><div class="val">{{ s.activeBoardMembers }}</div></mat-card>
          <mat-card class="gov-kpi"><div class="lbl">Scheduled Meetings</div><div class="val">{{ s.scheduledMeetings }}</div></mat-card>
          <mat-card class="gov-kpi"><div class="lbl">Passed Resolutions</div><div class="val">{{ s.passedResolutions }}</div></mat-card>
          <mat-card class="gov-kpi"><div class="lbl">Active Policies</div><div class="val">{{ s.activePolicies }}</div></mat-card>
          <mat-card class="gov-kpi"><div class="lbl">Upcoming Filings</div><div class="val">{{ s.upcomingFilings }}</div></mat-card>
          <mat-card class="gov-kpi"><div class="lbl">Overdue Filings</div><div class="val warn">{{ s.overdueFilings }}</div></mat-card>
        </div>
      }

      <nav mat-tab-nav-bar [tabPanel]="tabPanel">
        @for (link of navLinks; track link.path) {
          <a mat-tab-link [routerLink]="link.path" routerLinkActive #rla="routerLinkActive" [active]="rla.isActive">
            {{ link.label }}
          </a>
        }
      </nav>
      <mat-tab-nav-panel #tabPanel>
        <div class="gov-content"><router-outlet /></div>
      </mat-tab-nav-panel>
    </div>
  `,
  styles: [`
    .gov-page { padding: 24px; }
    .gov-header { margin-bottom: 16px; }
    .gov-header h1 { margin: 0 0 4px; font-size: 24px; font-weight: 600; }
    .gov-subtitle { margin: 0; color: #64748b; font-size: 14px; }
    .gov-kpi-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; margin-bottom: 20px; }
    .gov-kpi { padding: 14px 16px; }
    .lbl { font-size: 12px; color: #64748b; margin-bottom: 4px; }
    .val { font-size: 22px; font-weight: 600; }
    .val.warn { color: #b91c1c; }
    .gov-content { padding-top: 20px; }
  `],
})
export default class GovernanceShellComponent implements OnInit {
  private readonly service = inject(GovernanceService);
  readonly summary = signal<GovernanceSummaryDto | null>(null);

  readonly navLinks = [
    { path: 'board', label: 'Board Members' },
    { path: 'meetings', label: 'Meetings & Resolutions' },
    { path: 'policies', label: 'Policies' },
    { path: 'compliance', label: 'ACSO Compliance Calendar' },
    { path: 'action-items', label: 'Action Items' },
  ];

  ngOnInit(): void {
    this.service.getSummary().subscribe({ next: (s) => this.summary.set(s) });
  }
}

import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCardModule } from '@angular/material/card';
import { HrService } from '../../services/hr.service';
import { HrSummaryDto } from '../../models/hr.model';

@Component({
  selector: 'hr-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, MatTabsModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="hr-page">
      <div class="hr-header">
        <h1>HR &amp; Organization Structure</h1>
        <p class="hr-subtitle">Employees, departments, positions, grant-linked employment contracts, and leave requests.</p>
      </div>

      @if (summary(); as s) {
        <div class="hr-kpi-row">
          <mat-card class="hr-kpi"><div class="lbl">Active Employees</div><div class="val">{{ s.activeEmployees }}</div></mat-card>
          <mat-card class="hr-kpi"><div class="lbl">Departments</div><div class="val">{{ s.activeDepartments }}</div></mat-card>
          <mat-card class="hr-kpi"><div class="lbl">Active Contracts</div><div class="val">{{ s.activeContracts }}</div></mat-card>
          <mat-card class="hr-kpi"><div class="lbl">Expiring (30d)</div><div class="val">{{ s.contractsExpiringIn30Days }}</div></mat-card>
          <mat-card class="hr-kpi"><div class="lbl">Pending Leave</div><div class="val">{{ s.pendingLeaveRequests }}</div></mat-card>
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
        <div class="hr-content"><router-outlet /></div>
      </mat-tab-nav-panel>
    </div>
  `,
  styles: [`
    .hr-page { padding: 24px; }
    .hr-header { margin-bottom: 16px; }
    .hr-header h1 { margin: 0 0 4px; font-size: 24px; font-weight: 600; }
    .hr-subtitle { margin: 0; color: #64748b; font-size: 14px; }
    .hr-kpi-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; margin-bottom: 20px; }
    .hr-kpi { padding: 14px 16px; }
    .lbl { font-size: 12px; color: #64748b; margin-bottom: 4px; }
    .val { font-size: 22px; font-weight: 600; }
    .hr-content { padding-top: 20px; }
  `],
})
export default class HrShellComponent implements OnInit {
  private readonly service = inject(HrService);
  readonly summary = signal<HrSummaryDto | null>(null);

  readonly navLinks = [
    { path: 'employees', label: 'Employees' },
    { path: 'departments', label: 'Departments & Positions' },
    { path: 'contracts', label: 'Contracts' },
    { path: 'leave', label: 'Leave Requests' },
    { path: 'timesheets', label: 'Timesheets & Effort Allocation' },
    { path: 'attendance', label: 'Attendance Log' },
    { path: 'payroll-export', label: 'Payroll Cost Allocation' },
  ];

  ngOnInit(): void {
    this.service.getSummary().subscribe({ next: (s) => this.summary.set(s) });
  }
}

import { Component, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { HealthStatus } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-health-status-card',
  standalone: true,
  imports: [DatePipe, MatCardModule],
  template: `
    <mat-card class="health-card">
      <div class="card-header">
        <span class="title">{{ title() }}</span>
        <span class="status-dot" [class]="'dot-' + status().toLowerCase()"></span>
      </div>
      <div class="metric">{{ metric() || status() }}</div>
      @if (subtitle()) {
        <div class="subtitle">{{ subtitle() }}</div>
      }
      @if (lastChecked()) {
        <div class="checked">Checked {{ lastChecked() | date: 'shortTime' }}</div>
      }
    </mat-card>
  `,
  styles: [`
    .health-card { padding: 16px; display: flex; flex-direction: column; gap: 6px; }
    .card-header { display: flex; justify-content: space-between; align-items: center; }
    .title { font-size: 14px; font-weight: 600; }
    .status-dot { width: 10px; height: 10px; border-radius: 50%; display: inline-block; }
    .dot-healthy { background: #10b981; }
    .dot-degraded { background: #f59e0b; }
    .dot-unhealthy { background: #ef4444; }
    .dot-unknown { background: #94a3b8; }
    .metric { font-size: 20px; font-weight: 700; }
    .subtitle { font-size: 12px; color: #64748b; }
    .checked { font-size: 11px; color: #94a3b8; margin-top: 4px; }
  `],
})
export class HealthStatusCardComponent {
  readonly title = input.required<string>();
  readonly status = input<HealthStatus>('Unknown');
  readonly metric = input<string | null>(null);
  readonly subtitle = input<string | null>(null);
  readonly lastChecked = input<string | null>(null);
}

import { Component, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { HealthStatus } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-platform-status-banner',
  standalone: true,
  imports: [DatePipe, MatButtonModule, MatIconModule],
  template: `
    <div class="banner" [class]="'banner status-' + status().toLowerCase()">
      <div class="banner-left">
        <mat-icon class="status-icon">{{ iconFor(status()) }}</mat-icon>
        <div>
          <div class="status-title">{{ titleFor(status()) }}</div>
          @if (lastCheckedAt()) {
            <div class="status-meta">
              Last updated {{ lastCheckedAt() | date: 'medium' }}
            </div>
          }
        </div>
      </div>
      <button mat-stroked-button (click)="refresh.emit()">
        <mat-icon>refresh</mat-icon>
        Refresh
      </button>
    </div>
  `,
  styles: [`
    .banner {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 20px;
      border-radius: 10px;
      border-left: 5px solid transparent;
    }
    .status-healthy { background: #ecfdf5; border-left-color: #10b981; color: #065f46; }
    .status-degraded { background: #fffbeb; border-left-color: #f59e0b; color: #92400e; }
    .status-unhealthy { background: #fef2f2; border-left-color: #ef4444; color: #991b1b; }
    .status-unknown { background: #f1f5f9; border-left-color: #64748b; color: #334155; }
    .banner-left { display: flex; align-items: center; gap: 14px; }
    .status-icon { font-size: 32px; width: 32px; height: 32px; }
    .status-title { font-size: 18px; font-weight: 600; }
    .status-meta { font-size: 12px; opacity: 0.8; margin-top: 2px; }
  `],
})
export class PlatformStatusBannerComponent {
  readonly status = input<HealthStatus>('Unknown');
  readonly lastCheckedAt = input<string | null>(null);
  readonly refresh = output<void>();

  iconFor(status: HealthStatus): string {
    switch (status) {
      case 'Healthy': return 'check_circle';
      case 'Degraded': return 'warning';
      case 'Unhealthy': return 'error';
      default: return 'help';
    }
  }

  titleFor(status: HealthStatus): string {
    switch (status) {
      case 'Healthy': return 'All Systems Operational';
      case 'Degraded': return 'System Performance Degraded';
      case 'Unhealthy': return 'Critical System Outage Detected';
      default: return 'System Health Status Pending';
    }
  }
}

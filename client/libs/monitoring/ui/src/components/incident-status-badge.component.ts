import { Component, input } from '@angular/core';
import { IncidentStatus } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-incident-status-badge',
  standalone: true,
  template: `<span class="badge" [class]="'st-' + status().toLowerCase()">{{ labelFor(status()) }}</span>`,
  styles: [`
    .badge {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 12px;
      font-size: 11px;
      font-weight: 600;
      white-space: nowrap;
    }
    .st-new { background: #fee2e2; color: #991b1b; }
    .st-acknowledged { background: #ffedd5; color: #9a3412; }
    .st-investigating { background: #e0e7ff; color: #3730a3; }
    .st-inprogress { background: #dbeafe; color: #1d4ed8; }
    .st-resolved { background: #d1fae5; color: #065f46; }
    .st-reopened { background: #fce7f3; color: #9d174d; }
  `],
})
export class IncidentStatusBadgeComponent {
  readonly status = input.required<IncidentStatus>();

  labelFor(status: IncidentStatus): string {
    return status === 'InProgress' ? 'In Progress' : status;
  }
}

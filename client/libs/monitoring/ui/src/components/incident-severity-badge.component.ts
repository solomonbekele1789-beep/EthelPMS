import { Component, input } from '@angular/core';
import { IncidentSeverity } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-incident-severity-badge',
  standalone: true,
  template: `<span class="badge" [class]="'sev-' + severity().toLowerCase()">{{ severity() }}</span>`,
  styles: [`
    .badge {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 12px;
      font-size: 11px;
      font-weight: 600;
      white-space: nowrap;
    }
    .sev-critical { background: #dc2626; color: #ffffff; }
    .sev-high { background: #ea580c; color: #ffffff; }
    .sev-medium { background: #fef08a; color: #854d0e; }
    .sev-low { background: #dbeafe; color: #1e40af; }
    .sev-informational { background: #e2e8f0; color: #475569; }
  `],
})
export class IncidentSeverityBadgeComponent {
  readonly severity = input.required<IncidentSeverity>();
}

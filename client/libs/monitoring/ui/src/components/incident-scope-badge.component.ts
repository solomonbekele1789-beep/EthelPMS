import { Component, input } from '@angular/core';
import { IncidentScope } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-incident-scope-badge',
  standalone: true,
  template: `<span class="badge" [class]="'scope-' + scope().toLowerCase()">{{ labelFor(scope()) }}</span>`,
  styles: [`
    .badge {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 12px;
      font-size: 11px;
      font-weight: 600;
      white-space: nowrap;
    }
    .scope-tenantspecific { background: #dbeafe; color: #1d4ed8; }
    .scope-multitenant { background: #fef3c7; color: #b45309; }
    .scope-platform { background: #fee2e2; color: #b91c1c; }
  `],
})
export class IncidentScopeBadgeComponent {
  readonly scope = input.required<IncidentScope>();

  labelFor(scope: IncidentScope): string {
    switch (scope) {
      case 'TenantSpecific': return 'Tenant-Specific';
      case 'MultiTenant': return 'Multi-Tenant';
      case 'Platform': return 'Platform-Wide';
    }
  }
}

import { Routes } from '@angular/router';
import { moduleGuard } from '@ethelpms/shared/core';

export const fieldOpsRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/field-ops-shell/field-ops-shell.component').then(
        (m) => m.FieldOpsShellComponent
      ),
    data: { breadcrumb: 'Field Operations' },
  },
];

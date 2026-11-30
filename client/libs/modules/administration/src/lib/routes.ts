import { Routes } from '@angular/router';
import { permissionGuard } from '@ethelpms/shared/core';

export const administrationRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/administration-shell/administration-shell.component'),
    canActivate: [permissionGuard],
    data: { permission: 'admin.requests.read', breadcrumb: 'Administration' },
  },
];

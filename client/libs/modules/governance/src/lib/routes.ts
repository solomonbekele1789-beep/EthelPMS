import { Routes } from '@angular/router';
import { permissionGuard } from '@ethelpms/shared/core';

export const governanceRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/governance-shell/governance-shell.component'),
    data: { breadcrumb: 'Governance' },
    children: [
      { path: '', redirectTo: 'board', pathMatch: 'full' },
      {
        path: 'board',
        loadComponent: () => import('./pages/board-member-list/board-member-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'governance.board.read', breadcrumb: 'Board Members' },
      },
      {
        path: 'meetings',
        loadComponent: () => import('./pages/meeting-resolution-list/meeting-resolution-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'governance.meetings.read', breadcrumb: 'Meetings' },
      },
      {
        path: 'policies',
        loadComponent: () => import('./pages/policy-list/policy-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'governance.policies.read', breadcrumb: 'Policies' },
      },
      {
        path: 'compliance',
        loadComponent: () => import('./pages/compliance-calendar/compliance-calendar.component'),
        canActivate: [permissionGuard],
        data: { permission: 'governance.compliance.read', breadcrumb: 'Compliance Calendar' },
      },
      {
        path: 'action-items',
        loadComponent: () => import('./pages/action-items/action-items.component'),
        canActivate: [permissionGuard],
        data: { permission: 'governance.meetings.read', breadcrumb: 'Action Items' },
      },
    ],
  },
];

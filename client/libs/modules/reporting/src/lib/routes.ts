import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { permissionGuard } from '@ethelpms/shared/core';
import { reportingReducer, REPORTING_FEATURE_KEY } from './store/report.reducer';
import { ReportEffects } from './store/report.effects';

export const reportingRoutes: Routes = [
  {
    path: '',
    providers: [
      provideState(REPORTING_FEATURE_KEY, reportingReducer),
      provideEffects([ReportEffects]),
    ],
    children: [
      {
        path: '',
        loadComponent: () => import('./pages/report-list/report-list.component'),
        data: { breadcrumb: 'Reporting' },
      },
      {
        path: 'create',
        loadComponent: () => import('./pages/report-create/report-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'reporting.reports.create', breadcrumb: 'New Report' },
      },
      {
        path: 'templates',
        loadComponent: () => import('./pages/report-template-list/report-template-list.component'),
        data: { breadcrumb: 'Templates' },
      },
      {
        path: 'templates/:id',
        loadComponent: () => import('./pages/report-template-detail/report-template-detail.component'),
        canActivate: [permissionGuard],
        data: { permission: 'reporting.reports.update', breadcrumb: 'Template Details' },
      },
      {
        path: 'financial-summary',
        loadComponent: () => import('./pages/financial-summary/financial-summary.component'),
        data: { breadcrumb: 'Financial Summary' },
      },
      {
        path: ':id',
        loadComponent: () => import('./pages/report-detail/report-detail.component'),
        data: { breadcrumb: 'Report Details' },
      },
    ],
  },
];

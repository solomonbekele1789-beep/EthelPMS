import { Routes } from '@angular/router';
import { permissionGuard } from '@ethelpms/shared/core';

export const hrRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/hr-shell/hr-shell.component'),
    data: { breadcrumb: 'HR' },
    children: [
      { path: '', redirectTo: 'employees', pathMatch: 'full' },
      {
        path: 'employees',
        loadComponent: () => import('./pages/employee-list/employee-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'hr.employees.read', breadcrumb: 'Employees' },
      },
      {
        path: 'departments',
        loadComponent: () => import('./pages/department-position-list/department-position-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'hr.departments.read', breadcrumb: 'Departments & Positions' },
      },
      {
        path: 'contracts',
        loadComponent: () => import('./pages/contract-list/contract-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'hr.contracts.read', breadcrumb: 'Employment Contracts' },
      },
      {
        path: 'leave',
        loadComponent: () => import('./pages/leave-request-list/leave-request-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'hr.leave.read', breadcrumb: 'Leave Requests' },
      },
      {
        path: 'timesheets',
        loadComponent: () => import('./pages/timesheets/timesheets.component').then(m => m.TimesheetsComponent),
        canActivate: [permissionGuard],
        data: { permission: 'hr.timesheets.read', breadcrumb: 'Timesheets' },
      },
      {
        path: 'attendance',
        loadComponent: () => import('./pages/attendance/attendance.component').then(m => m.AttendanceComponent),
        canActivate: [permissionGuard],
        data: { permission: 'hr.attendance.read', breadcrumb: 'Attendance' },
      },
      {
        path: 'payroll-export',
        loadComponent: () => import('./pages/payroll-export/payroll-export.component').then(m => m.PayrollExportComponent),
        canActivate: [permissionGuard],
        data: { permission: 'hr.payroll.read', breadcrumb: 'Payroll Export' },
      },
    ],
  },
];

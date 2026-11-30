import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { permissionGuard } from '@ethelpms/shared/core';
import { FUND_ACCOUNTING_FEATURE_KEY, fundAccountingReducer } from './store/fund-accounting.reducer';
import { FundAccountingEffects } from './store/fund-accounting.effects';

export const fundAccountingRoutes: Routes = [
  {
    path: '',
    providers: [
      provideState(FUND_ACCOUNTING_FEATURE_KEY, fundAccountingReducer),
      provideEffects([FundAccountingEffects])
    ],
    children: [
      { path: '', redirectTo: 'accounts', pathMatch: 'full' },
      {
        path: 'accounts',
        loadComponent: () => import('./pages/account-list/account-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.accounts.read', breadcrumb: 'Chart of Accounts' }
      },
      {
        path: 'fund-codes',
        loadComponent: () => import('./pages/fund-code-list/fund-code-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.funds.read', breadcrumb: 'Fund Codes' }
      },
      {
        path: 'journals',
        loadComponent: () => import('./pages/journal-list/journal-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.journals.read', breadcrumb: 'Journal Entries' }
      },
      {
        path: 'journals/create',
        loadComponent: () => import('./pages/journal-create/journal-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.journals.create', breadcrumb: 'New Journal Entry' }
      },
      {
        path: 'budgets',
        loadComponent: () => import('./pages/budget-list/budget-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.budgets.read', breadcrumb: 'Budgets' }
      },
      {
        path: 'budgets/create',
        loadComponent: () => import('./pages/budget-create/budget-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.budgets.create', breadcrumb: 'New Budget' }
      },
      {
        path: 'budgets/:id',
        loadComponent: () => import('./pages/budget-detail/budget-detail.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.budgets.read', breadcrumb: 'Budget Details' }
      },
      {
        path: 'statements',
        loadComponent: () => import('./pages/financial-statements/financial-statements.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.journals.read', breadcrumb: 'Financial Statements' }
      },
      {
        path: 'subledgers',
        loadComponent: () => import('./pages/apar-subledgers/apar-subledgers.component'),
        canActivate: [permissionGuard],
        data: { permission: 'fundacct.journals.read', breadcrumb: 'AP/AR Sub-Ledgers' }
      }
    ]
  }
];

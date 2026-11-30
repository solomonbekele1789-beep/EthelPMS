import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { permissionGuard } from '@ethelpms/shared/core';
import { TRAINING_FEATURE_KEY, trainingReducer } from './store/training.reducer';
import { TrainingEffects } from './store/training.effects';

export const trainingRoutes: Routes = [
  {
    path: '',
    providers: [
      provideState(TRAINING_FEATURE_KEY, trainingReducer),
      provideEffects([TrainingEffects])
    ],
    children: [
      { path: '', redirectTo: 'programs', pathMatch: 'full' },
      {
        path: 'programs',
        loadComponent: () => import('./pages/program-list/program-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.programs.read', breadcrumb: 'Training Programs' }
      },
      {
        path: 'programs/create',
        loadComponent: () => import('./pages/program-create/program-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.programs.create', breadcrumb: 'New Program' }
      },
      {
        path: 'programs/:id',
        loadComponent: () => import('./pages/program-detail/program-detail.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.programs.read', breadcrumb: 'Program Details' }
      },
      {
        path: 'sessions',
        loadComponent: () => import('./pages/session-list/session-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.sessions.read', breadcrumb: 'Training Sessions' }
      },
      {
        path: 'sessions/create',
        loadComponent: () => import('./pages/session-create/session-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.sessions.create', breadcrumb: 'New Session' }
      },
      {
        path: 'sessions/:id',
        loadComponent: () => import('./pages/session-detail/session-detail.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.sessions.read', breadcrumb: 'Session Details' }
      },
      {
        path: 'trainers',
        loadComponent: () => import('./pages/trainer-list/trainer-list.component'),
        canActivate: [permissionGuard],
        data: { permission: 'training.trainers.read', breadcrumb: 'Trainers' }
      }
    ]
  }
];

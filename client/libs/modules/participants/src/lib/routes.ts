import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { permissionGuard } from '@ethelpms/shared/core';
import { participantsReducer, PARTICIPANTS_FEATURE_KEY } from './store/participants.reducer';
import { ParticipantsEffects } from './store/participants.effects';

export const participantRoutes: Routes = [
  {
    path: '',
    providers: [
      provideState(PARTICIPANTS_FEATURE_KEY, participantsReducer),
      provideEffects([ParticipantsEffects]),
    ],
    children: [
      {
        path: '',
        loadComponent: () => import('./pages/participant-list/participant-list.component'),
        data: { breadcrumb: 'Participants' },
      },
      {
        path: 'create',
        loadComponent: () => import('./pages/participant-create/participant-create.component'),
        canActivate: [permissionGuard],
        data: { permission: 'participants.profiles.create', breadcrumb: 'New Participant' },
      },
      {
        path: 'graduation/benchmarks',
        loadComponent: () => import('./pages/graduation-benchmarks/graduation-benchmarks.component'),
        data: { breadcrumb: 'Graduation Benchmarks' },
      },
      {
        path: 'graduation/pipeline',
        loadComponent: () => import('./pages/graduation-pipeline/graduation-pipeline.component'),
        data: { breadcrumb: 'Graduation Pipeline' },
      },
      {
        path: 'graduation/decisions',
        loadComponent: () => import('./pages/graduation-decisions/graduation-decisions.component'),
        data: { breadcrumb: 'Graduation Decisions' },
      },
      {
        path: ':id',
        loadComponent: () => import('./pages/participant-detail/participant-detail.component'),
        data: { breadcrumb: 'Participant Details' },
      },
    ],
  },
];

import { Routes } from '@angular/router';

export const travelRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/travel-shell/travel-shell.component').then(
        (m) => m.TravelShellComponent
      ),
    data: { breadcrumb: 'Travel' },
  },
];

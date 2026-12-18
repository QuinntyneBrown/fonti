import { Routes } from '@angular/router';

export const JOBS_ROUTES: Routes = [
  {
    path: '',
    title: 'Jobs · Fonti',
    loadComponent: () => import('./jobs-page').then((m) => m.JobsPage),
  },
  {
    path: ':id',
    title: 'Run · Fonti',
    loadComponent: () => import('./run-page').then((m) => m.RunPage),
  },
];

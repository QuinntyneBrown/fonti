import { Routes } from '@angular/router';
import { JobsPage } from './jobs-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const JOBS_ROUTES: Routes = [
  {
    path: '',
    title: 'Jobs · Fonti',
    component: JobsPage,
  },
  {
    path: ':id',
    title: 'Run · Fonti',
    loadComponent: () => import('./run-page').then((m) => m.RunPage),
  },
];

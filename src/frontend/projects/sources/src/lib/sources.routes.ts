import { Routes } from '@angular/router';

export const SOURCES_ROUTES: Routes = [
  {
    path: '',
    title: 'Sources · Fonti',
    loadComponent: () => import('./sources-page').then((m) => m.SourcesPage),
  },
];

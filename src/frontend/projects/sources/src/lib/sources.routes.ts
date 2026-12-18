import { Routes } from '@angular/router';

/** The drawer is a child route, so opening and closing a source keeps the list as it is. */
export const SOURCES_ROUTES: Routes = [
  {
    path: '',
    title: 'Sources · Fonti',
    loadComponent: () => import('./sources-page').then((m) => m.SourcesPage),
    children: [
      { path: '', children: [] },
      {
        path: ':id',
        title: 'Source · Fonti',
        loadComponent: () => import('./source-drawer').then((m) => m.SourceDrawer),
      },
    ],
  },
];

import { Routes } from '@angular/router';
import { SourcesPage } from './sources-page';

/** The drawer is a child route, so opening and closing a source keeps the list as it is. */
export const SOURCES_ROUTES: Routes = [
  {
    path: '',
    title: 'Sources · Fonti',
    component: SourcesPage,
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

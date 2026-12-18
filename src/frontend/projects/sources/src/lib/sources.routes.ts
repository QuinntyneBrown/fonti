import { Routes } from '@angular/router';
import { SourcesPage } from './sources-page';

/** The drawer is a child route, so opening and closing a source keeps the list as it is. */
export const SOURCES_ROUTES: Routes = [
  {
    path: 'troubleshoot',
    title: 'Troubleshoot · Fonti',
    loadComponent: () => import('./troubleshoot-page').then((m) => m.TroubleshootPage),
  },
  {
    path: 'compare',
    title: 'Compare sources · Fonti',
    loadComponent: () => import('./compare-page').then((m) => m.ComparePage),
  },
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

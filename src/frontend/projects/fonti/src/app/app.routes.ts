import { Routes } from '@angular/router';
import { NotFoundPage } from './pages/not-found-page';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () => import('@fonti/dashboard').then((m) => m.DASHBOARD_ROUTES),
  },
  { path: 'sources', loadChildren: () => import('@fonti/sources').then((m) => m.SOURCES_ROUTES) },
  { path: 'jobs', loadChildren: () => import('@fonti/jobs').then((m) => m.JOBS_ROUTES) },
  {
    path: 'campaigns',
    loadChildren: () => import('@fonti/campaigns').then((m) => m.CAMPAIGNS_ROUTES),
  },
  { path: 'tags', loadChildren: () => import('@fonti/tags').then((m) => m.TAGS_ROUTES) },
  {
    path: 'profiles',
    loadChildren: () => import('@fonti/profiles').then((m) => m.PROFILES_ROUTES),
  },
  {
    path: 'settings',
    loadChildren: () => import('@fonti/settings').then((m) => m.SETTINGS_ROUTES),
  },
  { path: 'sign-in', loadChildren: () => import('@fonti/settings').then((m) => m.SIGN_IN_ROUTES) },
  { path: '**', title: 'Page not found · Fonti', component: NotFoundPage },
];

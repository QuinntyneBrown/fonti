import { Routes } from '@angular/router';

export const SETTINGS_ROUTES: Routes = [
  {
    path: '',
    title: 'Settings · Fonti',
    loadComponent: () => import('./settings-page').then((m) => m.SettingsPage),
  },
];

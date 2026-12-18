import { Routes } from '@angular/router';

export const PROFILES_ROUTES: Routes = [
  {
    path: '',
    title: 'Profiles · Fonti',
    loadComponent: () => import('./profiles-page').then((m) => m.ProfilesPage),
  },
  {
    path: ':id',
    title: 'Profile · Fonti',
    loadComponent: () => import('./profile-page').then((m) => m.ProfilePage),
  },
];

import { Routes } from '@angular/router';
import { ProfilesPage } from './profiles-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const PROFILES_ROUTES: Routes = [
  {
    path: '',
    title: 'Profiles · Fonti',
    component: ProfilesPage,
  },
  {
    path: ':id',
    title: 'Profile · Fonti',
    loadComponent: () => import('./profile-page').then((m) => m.ProfilePage),
  },
];

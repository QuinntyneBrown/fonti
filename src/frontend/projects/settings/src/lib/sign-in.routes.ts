import { Routes } from '@angular/router';

export const SIGN_IN_ROUTES: Routes = [
  {
    path: '',
    title: 'Sign in · Fonti',
    loadComponent: () => import('./sign-in/sign-in-page').then((m) => m.SignInPage),
  },
];

import { Routes } from '@angular/router';
import { SignInPage } from './sign-in/sign-in-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const SIGN_IN_ROUTES: Routes = [
  {
    path: '',
    title: 'Sign in · Fonti',
    component: SignInPage,
  },
];

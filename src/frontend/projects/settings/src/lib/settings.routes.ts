import { Routes } from '@angular/router';
import { SettingsPage } from './settings-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const SETTINGS_ROUTES: Routes = [
  {
    path: '',
    title: 'Settings · Fonti',
    component: SettingsPage,
  },
];

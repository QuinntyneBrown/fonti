import { Routes } from '@angular/router';
import { DashboardPage } from './dashboard-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const DASHBOARD_ROUTES: Routes = [
  {
    path: '',
    title: 'Dashboard · Fonti',
    component: DashboardPage,
  },
];

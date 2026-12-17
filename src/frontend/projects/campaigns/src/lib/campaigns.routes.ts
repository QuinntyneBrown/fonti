import { Routes } from '@angular/router';

export const CAMPAIGNS_ROUTES: Routes = [
  {
    path: '',
    title: 'Campaigns · Fonti',
    loadComponent: () => import('./campaigns-page').then((m) => m.CampaignsPage),
  },
];

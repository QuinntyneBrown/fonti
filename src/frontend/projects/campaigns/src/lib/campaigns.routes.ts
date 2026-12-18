import { Routes } from '@angular/router';
import { CampaignsPage } from './campaigns-page';

/** The library is loaded when its route is first opened; its first page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const CAMPAIGNS_ROUTES: Routes = [
  {
    path: '',
    title: 'Campaigns · Fonti',
    component: CampaignsPage,
  },
  {
    path: ':id',
    title: 'Campaign · Fonti',
    loadComponent: () => import('./campaign-page').then((m) => m.CampaignPage),
  },
];

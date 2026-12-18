import { Routes } from '@angular/router';
import { TagsPage } from './tags-page';

/** The library is loaded when its route is first opened; its page comes with it, so the page asks for its data one round trip sooner (L2-060). */
export const TAGS_ROUTES: Routes = [
  {
    path: '',
    title: 'Tags · Fonti',
    component: TagsPage,
  },
];

import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'policies' },
  {
    path: 'quotes/new',
    title: 'New quote · Northgate Cover',
    loadComponent: () => import('./features/quotes/quote-form/quote-form').then((m) => m.QuoteForm),
  },
  {
    path: 'quotes',
    title: 'Quotes · Northgate Cover',
    loadComponent: () => import('./features/quotes/quote-list/quote-list').then((m) => m.QuoteList),
  },
  {
    path: 'quotes/:id',
    title: 'Quote · Northgate Cover',
    loadComponent: () => import('./features/quotes/quote-detail/quote-detail').then((m) => m.QuoteDetail),
  },
  {
    path: 'policies',
    title: 'Policies · Northgate Cover',
    loadComponent: () => import('./features/policies/policy-list/policy-list').then((m) => m.PolicyList),
  },
  {
    path: 'policies/:id',
    title: 'Policy · Northgate Cover',
    loadComponent: () => import('./features/policies/policy-detail/policy-detail').then((m) => m.PolicyDetail),
  },
  { path: '**', redirectTo: 'policies' },
];

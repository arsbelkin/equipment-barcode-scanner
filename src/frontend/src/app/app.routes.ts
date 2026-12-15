import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Вход · Equipment Scanner',
    loadComponent: () => import('./features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    data: { register: true },
    title: 'Регистрация · Equipment Scanner',
    loadComponent: () => import('./features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'scans' },
      {
        path: 'scans',
        title: 'Сканирования · Equipment Scanner',
        loadComponent: () => import('./features/scans/scans-page').then((m) => m.ScansPage),
      },
      {
        path: 'scans/:id',
        title: 'Результат сканирования · Equipment Scanner',
        loadComponent: () =>
          import('./features/scans/scan-detail-page').then((m) => m.ScanDetailPage),
      },
      {
        path: 'equipment/:id',
        title: 'Карточка оборудования · Equipment Scanner',
        loadComponent: () =>
          import('./features/equipment/equipment-page').then((m) => m.EquipmentPage),
      },
      {
        path: '**',
        title: 'Страница не найдена · Equipment Scanner',
        loadComponent: () => import('./layout/not-found-page').then((m) => m.NotFoundPage),
      },
    ],
  },
];

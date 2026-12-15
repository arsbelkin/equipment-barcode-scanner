import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard } from './core/auth.guard';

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
        path: 'equipment',
        title: 'Каталог оборудования · Equipment Scanner',
        loadComponent: () =>
          import('./features/equipment/equipment-list-page').then((m) => m.EquipmentListPage),
      },
      {
        path: 'equipment/new',
        canActivate: [adminGuard],
        title: 'Новое оборудование · Equipment Scanner',
        loadComponent: () =>
          import('./features/equipment/equipment-form-page').then((m) => m.EquipmentFormPage),
      },
      {
        path: 'equipment/:id/edit',
        canActivate: [adminGuard],
        title: 'Редактирование оборудования · Equipment Scanner',
        loadComponent: () =>
          import('./features/equipment/equipment-form-page').then((m) => m.EquipmentFormPage),
      },
      {
        path: 'equipment/:id',
        title: 'Карточка оборудования · Equipment Scanner',
        loadComponent: () =>
          import('./features/equipment/equipment-page').then((m) => m.EquipmentPage),
      },
      {
        path: 'equipment-types',
        canActivate: [adminGuard],
        data: { directory: 'types' },
        title: 'Типы оборудования · Equipment Scanner',
        loadComponent: () =>
          import('./features/directories/directory-page').then((m) => m.DirectoryPage),
      },
      {
        path: 'production-objects',
        canActivate: [adminGuard],
        data: { directory: 'objects' },
        title: 'Объекты добычи · Equipment Scanner',
        loadComponent: () =>
          import('./features/directories/directory-page').then((m) => m.DirectoryPage),
      },
      {
        path: 'forbidden',
        title: 'Доступ ограничен · Equipment Scanner',
        loadComponent: () => import('./layout/forbidden-page').then((m) => m.ForbiddenPage),
      },
      {
        path: '**',
        title: 'Страница не найдена · Equipment Scanner',
        loadComponent: () => import('./layout/not-found-page').then((m) => m.NotFoundPage),
      },
    ],
  },
];

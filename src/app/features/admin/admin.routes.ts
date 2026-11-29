/**
 * features/admin/admin.routes.ts — маршруты админ-панели.
 *
 * Роль в архитектуре: агрегатор фичи admin. Монтируется оболочкой AppShell
 * в core/config/app.routes.ts под путём '/admin'; доступ закрыт adminGuard.
 */
import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/admin-page/admin-page').then(m => m.AdminPage),
    title: 'КулиBook — Админ-панель',
  },
];

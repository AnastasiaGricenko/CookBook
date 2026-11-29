/**
 * core/navigation/guards.ts — функциональные guard'ы и их домашние маршруты.
 *
 * Роль в архитектуре: слой навигации core. Guard'ы не мутируют конфигурацию
 * маршрутов, а подключаются декларативно (canActivate). Точечное включение
 * реализовано немутирующим хелпером withGuards.
 *
 * Гарантии:
 *  - authGuard закрывает приватные маршруты и уводит гостя на /auth/register;
 *  - adminGuard пускает только администратора, остальных — на их домашний маршрут;
 *  - guestGuard не пускает авторизованного в раздел auth (ведёт на ROLE_HOME);
 *  - homeGuard канонизирует вход «/» и «**» на домашний маршрут роли;
 *  - проверка асинхронная: сессия восстанавливается по GET /auth/me,
 *    результат мемоизируется в AuthService — повторные навигации не шлют запросы;
 *  - зависимости берутся через inject() до первого await (injection context).
 */
import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../../shared/models';

/**
 * Домашний маршрут роли: администратор попадает в панель, обычный
 * пользователь — в каталог рецептов.
 */
export const ROLE_HOME: Record<UserRole, string> = {
  user: '/recipes',
  admin: '/admin',
};

export const authGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return (await auth.loadMe()) ? true : router.createUrlTree(['/auth/register']);
};

/** Пропускает только администратора; гостя — на вход, пользователя — в каталог. */
export const adminGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = await auth.loadMe();

  if (!user) {
    return router.createUrlTree(['/auth/login']);
  }

  return user.role === 'admin' ? true : router.createUrlTree(['/recipes']);
};

export const guestGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = await auth.loadMe();
  return user ? router.createUrlTree([ROLE_HOME[user.role]]) : true;
};

export const homeGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = await auth.loadMe();
  return router.createUrlTree([user ? ROLE_HOME[user.role] : '/recipes']);
};

/**
 * Немутирующий хелпер: добавляет guard к маршруту(ам) с подходящим path,
 * не изменяя исходный массив. Нужен для точечного включения защиты.
 */
export function withGuards(
  routes: Routes,
  pathMatcher: string | ((path: string) => boolean),
  guard: CanActivateFn,
): Routes {
  const matches =
    typeof pathMatcher === 'function' ? pathMatcher : (path: string) => path === pathMatcher;
  return routes.map(route =>
    route.path !== undefined && matches(route.path)
      ? { ...route, canActivate: [...(route.canActivate ?? []), guard] }
      : route,
  );
}

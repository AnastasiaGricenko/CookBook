/**
 * core/services/admin.service.ts — сервис админ-панели.
 *
 * Роль в архитектуре: тонкий слой над REST API /admin. Страница админки
 * зависит только от этого сервиса, а не от HttpClient напрямую.
 *
 * Гарантии:
 *  - методы возвращают Promise;
 *  - список пользователей и изменение блокировки — единственные операции панели;
 *  - права проверяет сервер, клиент лишь скрывает раздел у обычных пользователей.
 */
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AdminUser } from '../../shared/models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);

  /** Все пользователи с признаком блокировки (только для admin). */
  listUsers(): Promise<AdminUser[]> {
    return firstValueFrom(this.http.get<AdminUser[]>('admin/users'));
  }

  /** Ставит или снимает блокировку пользователя. */
  setBanned(id: string, isBanned: boolean): Promise<AdminUser> {
    return firstValueFrom(
      this.http.patch<AdminUser>(`admin/users/${id}/ban`, { isBanned }),
    );
  }
}

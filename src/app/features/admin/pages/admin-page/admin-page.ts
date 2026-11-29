/**
 * AdminPage — админ-панель.
 *
 * Роль в архитектуре: страница-контейнер фичи admin. Показывает всех
 * пользователей и все рецепты; администратор может блокировать/разблокировать
 * пользователей и перейти к редактированию любого рецепта.
 *
 * Гарантии:
 *  - доступ проверяет adminGuard на маршруте, а сервер — на каждом запросе;
 *  - блокировка себя недоступна (кнопка отключена, сервер тоже вернёт 403);
 *  - списки грузятся параллельно, ошибки показываются уведомлением.
 */
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminService } from '../../../../core/services/admin.service';
import { AuthService } from '../../../../core/services/auth.service';
import { RecipeService } from '../../../../core/services/recipe.service';
import { toApiError } from '../../../../shared/api-error';
import { AdminUser, RecipeCard } from '../../../../shared/models';
import { NotificationService } from '../../../../shared/notifications/notification-service';

/** Максимальный размер страницы, который принимает сервер. */
const ADMIN_PAGE_SIZE = 50;

@Component({
  selector: 'app-admin-page',
  imports: [RouterLink],
  templateUrl: './admin-page.html',
  styleUrl: './admin-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminPage implements OnInit {
  private readonly adminService = inject(AdminService);
  private readonly recipesService = inject(RecipeService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  private readonly usersState = signal<AdminUser[]>([]);
  private readonly recipesState = signal<RecipeCard[]>([]);
  private readonly loadingState = signal(false);
  private readonly busyIdState = signal<string | null>(null);

  protected readonly users = this.usersState.asReadonly();
  protected readonly recipes = this.recipesState.asReadonly();
  protected readonly loading = this.loadingState.asReadonly();
  protected readonly busyId = this.busyIdState.asReadonly();
  protected readonly currentUserId = computed(() => this.auth.currentUser()?.id ?? null);
  protected readonly bannedCount = computed(
    () => this.users().filter(user => user.isBanned).length,
  );

  ngOnInit(): void {
    void this.load();
  }

  /** Заблокировать или разблокировать пользователя. */
  protected async toggleBan(user: AdminUser): Promise<void> {
    if (this.busyIdState() !== null || user.id === this.currentUserId()) {
      return;
    }

    this.busyIdState.set(user.id);

    try {
      const updated = await this.adminService.setBanned(user.id, !user.isBanned);
      this.usersState.update(list =>
        list.map(item => (item.id === updated.id ? updated : item)),
      );

      this.notifications.show(
        updated.isBanned
          ? `Пользователь ${updated.login} заблокирован`
          : `Пользователь ${updated.login} разблокирован`,
        'success',
      );
    } catch (error) {
      this.notifications.show(toApiError(error).body.message, 'error');
    } finally {
      this.busyIdState.set(null);
    }
  }

  private async load(): Promise<void> {
    this.loadingState.set(true);

    try {
      const [users, recipes] = await Promise.all([
        this.adminService.listUsers(),
        this.loadAllRecipes(),
      ]);

      this.usersState.set(users);
      this.recipesState.set(recipes);
    } catch (error) {
      this.notifications.show(toApiError(error).body.message, 'error');
    } finally {
      this.loadingState.set(false);
    }
  }

  /** Забирает все страницы каталога, чтобы админ видел все рецепты. */
  private async loadAllRecipes(): Promise<RecipeCard[]> {
    const first = await this.recipesService.getList({
      query: '',
      page: 1,
      pageSize: ADMIN_PAGE_SIZE,
    });

    const items = [...first.items];

    for (let page = 2; items.length < first.total; page++) {
      const next = await this.recipesService.getList({
        query: '',
        page,
        pageSize: ADMIN_PAGE_SIZE,
      });

      if (next.items.length === 0) {
        break;
      }

      items.push(...next.items);
    }

    return items;
  }
}

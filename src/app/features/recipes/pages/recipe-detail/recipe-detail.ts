/**
 * RecipeDetailPage — страница отдельного рецепта.
 *
 * Роль в архитектуре: страница-контейнер фичи recipes. Получает :id как input
 * (withComponentInputBinding), загружает рецепт и похожие.
 * Составные блоки вынесены в components/ и получают данные через input.
 *
 * Гарантии:
 *  - id реактивен (effect перезагружает данные при переходах между рецептами);
 *  - рецепт и похожие грузятся параллельно;
 *  - ошибка не роняет страницу: показывается уведомление, состояние сбрасывается.
 */
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { toApiError } from '../../../../shared/api-error';
import { Recipe, RecipeCard as RecipeCardModel } from '../../../../shared/models';
import { NotificationService } from '../../../../shared/notifications/notification-service';
import { AuthService } from '../../../../core/services/auth.service';
import { RecipeService } from '../../../../core/services/recipe.service';
import { IngredientList } from '../../components/ingredient-list/ingredient-list';
import { NutritionGrid } from '../../components/nutrition-grid/nutrition-grid';
import { SeasoningPanel } from '../../components/seasoning-panel/seasoning-panel';
import { SimilarRecipes } from '../../components/similar-recipes/similar-recipes';
import { StepsSection } from '../../components/steps-section/steps-section';

@Component({
  selector: 'app-recipe-detail',
  imports: [NutritionGrid, IngredientList, SeasoningPanel, StepsSection, SimilarRecipes, RouterLink],
  templateUrl: './recipe-detail.html',
  styleUrl: './recipe-detail.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecipeDetailPage {
  private readonly recipesService = inject(RecipeService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  /** Идентификатор рецепта из маршрута (component input binding). */
  readonly id = input.required<string>();

  private readonly recipeState = signal<Recipe | null>(null);
  private readonly similarState = signal<RecipeCardModel[]>([]);

  protected readonly recipe = this.recipeState.asReadonly();
  protected readonly similar = this.similarState.asReadonly();

  /** Редактировать может автор рецепта или администратор. */
  protected readonly canEdit = computed(() => {
    const item = this.recipe();
    const user = this.auth.currentUser();
    return !!item && !!user && (user.role === 'admin' || user.id === item.authorId);
  });

  constructor() {
    // id реактивен: переход между рецептами переиспользует компонент.
    effect(() => {
      const id = this.id();
      void this.load(id);
    });
  }

  private async load(id: string): Promise<void> {
    try {
      const [recipe, similar] = await Promise.all([
        this.recipesService.get(id),
        this.recipesService.getSimilar(id),
      ]);
      this.recipeState.set(recipe);
      this.similarState.set(similar);
    } catch (error) {
      this.recipeState.set(null);
      this.similarState.set([]);
      this.notifications.show(toApiError(error).body.message, 'error');
    }
  }
}

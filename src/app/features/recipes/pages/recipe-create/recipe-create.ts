/**
 * RecipeCreatePage — страница создания и редактирования рецепта.
 *
 * Роль в архитектуре: страница-контейнер фичи recipes. Владеет формой с
 * динамическими списками ингредиентов и шагов, вызывает RecipeService и
 * уводит автора на карточку сохранённого рецепта.
 *
 * Гарантии:
 *  - страница доступна только авторизованным (authGuard на маршруте);
 *  - при наличии :id форма заполняется существующим рецептом;
 *  - обычный пользователь может редактировать только свои рецепты, admin — любые
 *    (клиент проверяет для UX, сервер — окончательно);
 *  - защита от двойного сабмита через контроллер submitting();
 *  - автора сервер берёт из сессии — в теле запроса его нет;
 *  - списки «приправы» и «теги» вводятся строкой через запятую и нормализуются.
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
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';
import { RecipeService } from '../../../../core/services/recipe.service';
import { toApiError } from '../../../../shared/api-error';
import { submitting } from '../../../../shared/loading/submitting';
import { NotificationService } from '../../../../shared/notifications/notification-service';
import { Difficulty, Recipe } from '../../../../shared/models';

/** Доступные изображения: своих ассетов у пользователя нет, выбор из каталога. */
const IMAGE_OPTIONS = [
  { value: '/assets/borsch.png', label: 'Борщ' },
  { value: '/assets/pasta-karbonara.png', label: 'Паста' },
  { value: '/assets/plov.png', label: 'Плов' },
  { value: '/assets/olivie.png', label: 'Салат' },
  { value: '/assets/bliny.png', label: 'Блины' },
  { value: '/assets/shashlik.png', label: 'Шашлык' },
  { value: '/assets/napoleon.png', label: 'Десерт' },
  { value: '/assets/solyanka.png', label: 'Солянка' },
] as const;

/** Строка «через запятую» → нормализованный список без пустых и дублей. */
function splitList(value: string): string[] {
  const seen = new Set<string>();

  return value
    .split(',')
    .map(item => item.trim())
    .filter(item => item.length > 0)
    .filter(item => {
      const key = item.toLowerCase();
      if (seen.has(key)) {
        return false;
      }
      seen.add(key);
      return true;
    });
}

@Component({
  selector: 'app-recipe-create',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './recipe-create.html',
  styleUrl: './recipe-create.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecipeCreatePage {
  private readonly fb = inject(FormBuilder);
  private readonly recipesService = inject(RecipeService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  /** Идентификатор рецепта из маршрута ':id/edit'; на создании отсутствует. */
  readonly id = input<string>();

  protected readonly isEdit = computed(() => this.id() !== undefined);
  protected readonly submitting = submitting();
  protected readonly loading = signal(false);
  protected readonly imageOptions = IMAGE_OPTIONS;

  private loadedId: string | null = null;

  protected readonly form = this.fb.group({
    title: ['', [Validators.required, Validators.maxLength(100)]],
    imageUrl: [IMAGE_OPTIONS[0].value as string, [Validators.required]],
    timeMinutes: [30, [Validators.required, Validators.min(1), Validators.max(1440)]],
    servings: [2, [Validators.required, Validators.min(1), Validators.max(100)]],
    difficulty: ['Средняя' as Difficulty, [Validators.required]],
    description: ['', [Validators.required, Validators.maxLength(1000)]],
    nutrition: this.fb.group({
      kcal: [0, [Validators.required, Validators.min(0), Validators.max(10000)]],
      protein: [0, [Validators.required, Validators.min(0), Validators.max(10000)]],
      fat: [0, [Validators.required, Validators.min(0), Validators.max(10000)]],
      carbs: [0, [Validators.required, Validators.min(0), Validators.max(10000)]],
    }),
    ingredients: this.fb.array([this.ingredientRow()]),
    seasonings: [''],
    steps: this.fb.array([this.stepRow()]),
    tags: [''],
  });

  constructor() {
    // id реактивен: переход между редактируемыми рецептами переиспользует компонент.
    effect(() => {
      const id = this.id();

      if (!id || id === this.loadedId) {
        return;
      }

      this.loadedId = id;
      void this.loadForEdit(id);
    });
  }

  protected get ingredients(): FormArray<FormGroup> {
    return this.form.controls.ingredients;
  }

  protected get steps(): FormArray<FormGroup> {
    return this.form.controls.steps;
  }

  protected addIngredient(): void {
    this.ingredients.push(this.ingredientRow());
  }

  protected removeIngredient(index: number): void {
    if (this.ingredients.length > 1) {
      this.ingredients.removeAt(index);
    }
  }

  protected addStep(): void {
    this.steps.push(this.stepRow());
  }

  protected removeStep(index: number): void {
    if (this.steps.length > 1) {
      this.steps.removeAt(index);
    }
  }

  protected onSubmit(): void {
    if (this.form.invalid || this.submitting.active()) {
      this.form.markAllAsTouched();
      return;
    }
    void this.submit();
  }

  private async submit(): Promise<void> {
    try {
      const value = this.form.getRawValue();
      const id = this.id();

      const params = {
        title: value.title ?? '',
        imageUrl: value.imageUrl ?? '',
        timeMinutes: Number(value.timeMinutes ?? 0),
        description: value.description ?? '',
        servings: Number(value.servings ?? 0),
        difficulty: (value.difficulty ?? 'Средняя') as Difficulty,
        nutrition: {
          kcal: Number(value.nutrition.kcal ?? 0),
          protein: Number(value.nutrition.protein ?? 0),
          fat: Number(value.nutrition.fat ?? 0),
          carbs: Number(value.nutrition.carbs ?? 0),
        },
        ingredients: value.ingredients.map(row => ({
          name: (row['name'] as string | null) ?? '',
          amount: (row['amount'] as string | null) ?? '',
        })),
        seasonings: splitList(value.seasonings ?? ''),
        steps: value.steps.map(row => ({
          title: (row['title'] as string | null) ?? '',
          text: (row['text'] as string | null) ?? '',
        })),
        tags: splitList(value.tags ?? ''),
      };

      const saved = await this.submitting.run(() =>
        id ? this.recipesService.update(id, params) : this.recipesService.create(params),
      );

      if (!saved) {
        return;
      }

      this.notifications.show(id ? 'Рецепт обновлён' : 'Рецепт добавлен', 'success');
      await this.router.navigate(['/recipes', saved.id]);
    } catch (error) {
      this.notifications.show(toApiError(error).body.message, 'error');
    }
  }

  /** Загружает рецепт и проверяет право на редактирование. */
  private async loadForEdit(id: string): Promise<void> {
    this.loading.set(true);

    try {
      const [recipe, me] = await Promise.all([
        this.recipesService.get(id),
        this.auth.loadMe(),
      ]);

      if (!me) {
        await this.router.navigate(['/auth/login']);
        return;
      }

      if (me.role !== 'admin' && me.id !== recipe.authorId) {
        this.notifications.show('Можно редактировать только свои рецепты', 'error');
        await this.router.navigate(['/recipes', id]);
        return;
      }

      this.patchForm(recipe);
    } catch (error) {
      this.notifications.show(toApiError(error).body.message, 'error');
      await this.router.navigate(['/recipes']);
    } finally {
      this.loading.set(false);
    }
  }

  private patchForm(recipe: Recipe): void {
    this.form.patchValue({
      title: recipe.title,
      imageUrl: recipe.imageUrl,
      timeMinutes: recipe.timeMinutes,
      servings: recipe.servings,
      difficulty: recipe.difficulty,
      description: recipe.description,
      nutrition: {
        kcal: recipe.nutrition.kcal,
        protein: recipe.nutrition.protein,
        fat: recipe.nutrition.fat,
        carbs: recipe.nutrition.carbs,
      },
      seasonings: recipe.seasonings.join(', '),
      tags: recipe.tags.join(', '),
    });

    this.ingredients.clear();
    for (const item of recipe.ingredients) {
      this.ingredients.push(this.ingredientRow(item.name, item.amount));
    }
    if (this.ingredients.length === 0) {
      this.ingredients.push(this.ingredientRow());
    }

    this.steps.clear();
    for (const item of recipe.steps) {
      this.steps.push(this.stepRow(item.title, item.text));
    }
    if (this.steps.length === 0) {
      this.steps.push(this.stepRow());
    }
  }

  private ingredientRow(name = '', amount = ''): FormGroup {
    return this.fb.group({
      name: [name, [Validators.required, Validators.maxLength(100)]],
      amount: [amount, [Validators.required, Validators.maxLength(100)]],
    });
  }

  private stepRow(title = '', text = ''): FormGroup {
    return this.fb.group({
      title: [title, [Validators.required, Validators.maxLength(100)]],
      text: [text, [Validators.required, Validators.maxLength(1000)]],
    });
  }
}

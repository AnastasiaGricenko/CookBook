namespace CookBook.Api.Presentation.Contracts;

/// <summary>Тело запроса входа. null-поля контроллер превращает в пустые строки.</summary>
public sealed record LoginRequest(string? Login, string? Password);

/// <summary>
/// Тело запроса регистрации. null-поля контроллер превращает в пустые строки.
/// Поле role намеренно отсутствует: регистрация всегда создаёт обычного пользователя.
/// </summary>
public sealed record RegisterRequest(string? Name, string? Login, string? Email, string? Password);

/// <summary>Тело запроса блокировки/разблокировки пользователя.</summary>
public sealed record SetBanRequest(bool? IsBanned);

/// <summary>Тело запроса создания/редактирования рецепта; автор берётся из сессии.</summary>
public sealed record SaveRecipeRequest(
    string? Title,
    string? ImageUrl,
    int? TimeMinutes,
    string? Description,
    int? Servings,
    string? Difficulty,
    NutritionRequest? Nutrition,
    IReadOnlyList<CreateIngredientRequest>? Ingredients,
    IReadOnlyList<string>? Seasonings,
    IReadOnlyList<CreateStepRequest>? Steps,
    IReadOnlyList<string>? Tags);

/// <summary>Пищевая ценность в теле создания рецепта.</summary>
public sealed record NutritionRequest(int? Kcal, int? Protein, int? Fat, int? Carbs);

/// <summary>Ингредиент в теле создания рецепта.</summary>
public sealed record CreateIngredientRequest(string? Name, string? Amount);

/// <summary>Шаг приготовления в теле создания рецепта.</summary>
public sealed record CreateStepRequest(string? Title, string? Text);

using CookBook.Api.Domain.Entities;
using CookBook.Api.Domain.Models;

namespace CookBook.Api.Domain.Services;

/// <summary>Доменный сервис каталога рецептов, создания и редактирования.</summary>
public interface IRecipeService
{
    /// <summary>Поиск по названию/автору и постраничная выдача карточек.</summary>
    Task<PagedResult<RecipeCard>> ListAsync(RecipeListQuery query, CancellationToken ct);

    /// <summary>Полный рецепт; отсутствует — <see cref="NotFoundException"/>.</summary>
    Task<Recipe> GetAsync(Guid id, CancellationToken ct);

    /// <summary>До 4 похожих рецептов, кроме текущего.</summary>
    Task<IReadOnlyList<RecipeCard>> GetSimilarAsync(Guid id, CancellationToken ct);

    /// <summary>Создаёт рецепт от имени авторизованного пользователя.</summary>
    Task<Recipe> CreateAsync(SaveRecipeCommand command, Guid authorId, CancellationToken ct);

    /// <summary>
    /// Редактирует рецепт. Обычный пользователь может менять только свои рецепты,
    /// администратор — любые. Нарушение прав → <see cref="ForbiddenException"/>.
    /// </summary>
    Task<Recipe> UpdateAsync(
        Guid id,
        SaveRecipeCommand command,
        Guid actorId,
        string actorRole,
        CancellationToken ct);
}

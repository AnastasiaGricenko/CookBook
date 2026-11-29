using CookBook.Api.Domain.Entities;

namespace CookBook.Api.Domain.Services;

/// <summary>Администрирование пользователей: просмотр и блокировка.</summary>
public interface IUserAdminService
{
    /// <summary>Все пользователи для админ-панели, от старых к новым.</summary>
    Task<IReadOnlyList<User>> ListAsync(CancellationToken ct);

    /// <summary>
    /// Ставит/снимает блокировку. Себя блокировать нельзя; чужой id → 404,
    /// не-администратор → 403.
    /// </summary>
    Task<User> SetBannedAsync(
        Guid actorId,
        Guid userId,
        bool isBanned,
        CancellationToken ct);
}

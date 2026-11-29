using CookBook.Api.Domain.Entities;
using CookBook.Api.Domain.Repositories;

namespace CookBook.Api.Domain.Services;

/// <summary>
/// Модерация пользователей администратором. Контроллер уже ограничен ролью,
/// но сервис повторно проверяет её: доменное правило не должно зависеть от HTTP.
/// </summary>
public sealed class UserAdminService(IUserRepository users) : IUserAdminService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken ct) =>
        await users.GetAllAsync(ct);

    /// <inheritdoc />
    public async Task<User> SetBannedAsync(
        Guid actorId,
        Guid userId,
        bool isBanned,
        CancellationToken ct)
    {
        var actor = await users.FindByIdAsync(actorId, ct)
            ?? throw new UnauthorizedException(Messages.Unauthorized);

        if (!string.Equals(actor.Role, UserRoles.Admin, StringComparison.Ordinal))
        {
            throw new ForbiddenException(Messages.Forbidden);
        }

        if (actorId == userId && isBanned)
        {
            throw new ForbiddenException(Messages.CannotBanSelf);
        }

        var user = await users.FindByIdAsync(userId, ct)
            ?? throw new NotFoundException(Messages.UserNotFound);

        if (user.IsBanned == isBanned)
        {
            return user;
        }

        user.IsBanned = isBanned;
        return await users.UpdateAsync(user, ct);
    }
}

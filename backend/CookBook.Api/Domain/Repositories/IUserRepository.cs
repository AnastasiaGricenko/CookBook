using CookBook.Api.Domain.Entities;

namespace CookBook.Api.Domain.Repositories;

/// <summary>Хранилище пользователей. Реализация живёт в инфраструктуре.</summary>
public interface IUserRepository
{
    /// <summary>Находит пользователя по нормализованному логину.</summary>
    Task<User?> FindByLoginAsync(string normalizedLogin, CancellationToken ct);

    /// <summary>Находит пользователя по нормализованному email.</summary>
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken ct);

    /// <summary>Находит пользователя по идентификатору.</summary>
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Все пользователи в порядке создания (для админ-панели).</summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct);

    /// <summary>Проверяет занятость логина.</summary>
    Task<bool> ExistsByLoginAsync(string normalizedLogin, CancellationToken ct);

    /// <summary>Проверяет занятость email.</summary>
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct);

    /// <summary>Добавляет пользователя и возвращает сохранённую сущность.</summary>
    Task<User> AddAsync(User user, CancellationToken ct);

    /// <summary>Сохраняет изменения пользователя (например, флаг блокировки).</summary>
    Task<User> UpdateAsync(User user, CancellationToken ct);
}

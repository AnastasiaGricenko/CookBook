namespace CookBook.Api.Domain.Entities;

/// <summary>
/// Пользователь каталога. Хранит только хеш пароля — открытый пароль не покидает
/// слой аутентификации и никогда не попадает в ответы API.
/// </summary>
public sealed class User
{
    /// <summary>Идентификатор пользователя.</summary>
    public Guid Id { get; set; }

    /// <summary>Логин (trim + нижний регистр), уникален без учёта регистра.</summary>
    public string Login { get; set; } = string.Empty;

    /// <summary>Нормализованный email (trim + нижний регистр).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2-хеш пароля; открытый пароль нигде не сохраняется.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>ФИО / отображаемое имя (trim).</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Роль: <see cref="UserRoles.User"/> либо <see cref="UserRoles.Admin"/>.
    /// Регистрация всегда создаёт обычного пользователя; администратор — сид.
    /// </summary>
    public string Role { get; set; } = UserRoles.User;

    /// <summary>
    /// Признак блокировки. Заблокированный пользователь не может войти,
    /// а уже выданный токен перестаёт приниматься на защищённых маршрутах.
    /// </summary>
    public bool IsBanned { get; set; }

    /// <summary>Аватар; null допустим.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>Момент создания (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

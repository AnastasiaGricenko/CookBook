namespace CookBook.Api.Domain.Security;

/// <summary>Хеширование и проверка паролей. Домен не знает алгоритма — только контракт.</summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Возвращает хеш в формате "pbkdf2-sha256$iterations$salt$key" (base64-части).
    /// Открытый пароль нигде не сохраняется.
    /// </summary>
    string Hash(string password);

    /// <summary>Проверяет пароль против сохранённого хеша с постоянным временем сравнения.</summary>
    bool Verify(string password, string storedHash);
}

/// <summary>Выдача подписанного токена доступа.</summary>
public interface ITokenService
{
    /// <summary>
    /// Создаёт токен для пользователя и возвращает его срок действия (UTC).
    /// В токен попадают идентификатор, роль и логин пользователя.
    /// </summary>
    (string Token, DateTime ExpiresAt) CreateAccessToken(Guid userId, string role, string login);
}

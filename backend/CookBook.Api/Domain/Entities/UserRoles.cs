namespace CookBook.Api.Domain.Entities;

/// <summary>
/// Словарь ролей пользователя. Роль — строка, а не enum, чтобы контракт API
/// и JWT совпадали с ролями клиента ({user, admin}) и не зависели от порядка
/// значений enum.
/// </summary>
public static class UserRoles
{
    /// <summary>Обычный пользователь; через публичную регистрацию создаётся только эта роль.</summary>
    public const string User = "user";

    /// <summary>Администратор; создаётся только сидом.</summary>
    public const string Admin = "admin";

    /// <summary>Все допустимые роли.</summary>
    public static readonly IReadOnlyList<string> All = [User, Admin];

    /// <summary>Проверяет, что строка входит в словарь ролей.</summary>
    public static bool IsValid(string? role) =>
        role is User or Admin;
}

namespace CookBook.Api.Domain.ValueObjects;

/// <summary>
/// Логин пользователя: 3..100 символов после trim, только латиница, цифры,
/// точка, дефис и подчёркивание. Хранится в нижнем регистре, поэтому поиск
/// не зависит от регистра ввода.
/// </summary>
public sealed record Login
{
    private const int MinLength = 3;
    private const int MaxLength = 100;

    private Login(string value) => Value = value;

    /// <summary>Нормализованное значение логина (нижний регистр).</summary>
    public string Value { get; }

    /// <summary>Создаёт объект-значение, проверяя обязательность, длину и набор символов.</summary>
    public static Login Create(string? raw)
    {
        var value = (raw ?? string.Empty).Trim();

        if (value.Length == 0)
        {
            throw DomainValidationException.InvalidForm(
                ValidationErrors.Field("login", ValidationTexts.Required));
        }

        if (value.Length < MinLength)
        {
            throw DomainValidationException.InvalidForm(
                ValidationErrors.Field("login", ValidationTexts.LoginMin));
        }

        if (value.Length > MaxLength)
        {
            throw DomainValidationException.InvalidForm(
                ValidationErrors.Field("login", ValidationTexts.LoginMax));
        }

        if (!value.All(IsAllowedCharacter))
        {
            throw DomainValidationException.InvalidForm(
                ValidationErrors.Field("login", ValidationTexts.LoginFormat));
        }

        return new Login(value.ToLowerInvariant());
    }

    private static bool IsAllowedCharacter(char value) =>
        char.IsAsciiLetterOrDigit(value) || value is '.' or '-' or '_';
}

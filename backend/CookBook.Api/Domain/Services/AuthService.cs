using CookBook.Api.Domain.Entities;
using CookBook.Api.Domain.Models;
using CookBook.Api.Domain.Repositories;
using CookBook.Api.Domain.Security;
using CookBook.Api.Domain.ValueObjects;

namespace CookBook.Api.Domain.Services;

/// <summary>
/// Аутентификация и регистрация. Содержательная логика (нормализация, проверка
/// пароля, занятость логина/email, выдача токена) сосредоточена здесь, а не в
/// контроллере. Регистрация всегда создаёт роль user; admin — только сид.
/// </summary>
public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IAuthService
{
    private const int PasswordMinLength = 6;
    private const int PasswordMaxLength = 128;

    /// <inheritdoc />
    public async Task<AuthResult> LoginAsync(LoginCommand command, CancellationToken ct)
    {
        // Логин нормализуется так же, как при регистрации. Битый логин не
        // раскрывает, существует ли пользователь: ответ всегда 401.
        var login = (command.Login ?? string.Empty).Trim().ToLowerInvariant();
        var user = login.Length == 0
            ? null
            : await users.FindByLoginAsync(login, ct);

        if (user is null || !passwordHasher.Verify(command.Password ?? string.Empty, user.PasswordHash))
        {
            throw new UnauthorizedException(Messages.WrongCredentials);
        }

        // Заблокированный пользователь не получает новый токен даже с верным паролем.
        if (user.IsBanned)
        {
            throw new ForbiddenException(Messages.UserBanned);
        }

        var (token, _) = tokenService.CreateAccessToken(user.Id, user.Role, user.Login);
        return new AuthResult(user, token);
    }

    /// <inheritdoc />
    public async Task<AuthResult> RegisterAsync(RegisterCommand command, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        PersonName? name = null;
        Login? login = null;
        Email? email = null;

        try
        {
            name = PersonName.Create(command.Name);
        }
        catch (DomainValidationException exception)
        {
            Merge(errors, exception.Errors);
        }

        try
        {
            login = Login.Create(command.Login);
        }
        catch (DomainValidationException exception)
        {
            Merge(errors, exception.Errors);
        }

        try
        {
            email = Email.Create(command.Email);
        }
        catch (DomainValidationException exception)
        {
            Merge(errors, exception.Errors);
        }

        var password = command.Password ?? string.Empty;
        if (password.Length == 0)
        {
            errors["password"] = [ValidationTexts.Required];
        }
        else if (password.Length < PasswordMinLength)
        {
            errors["password"] = [ValidationTexts.PasswordMin];
        }
        else if (password.Length > PasswordMaxLength)
        {
            errors["password"] = [ValidationTexts.PasswordMax];
        }

        if (errors.Count > 0)
        {
            throw DomainValidationException.InvalidForm(errors);
        }

        // Порядок конфликтов как у преподавателя: сначала логин, потом email.
        if (await users.ExistsByLoginAsync(login!.Value, ct))
        {
            throw new ConflictException(Messages.LoginTaken);
        }

        if (await users.ExistsByEmailAsync(email!.Value, ct))
        {
            throw new ConflictException(Messages.EmailTaken);
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Login = login.Value,
            Email = email.Value,
            PasswordHash = passwordHasher.Hash(password),
            FullName = name!.Value,
            // Регистрация через API всегда создаёт обычного пользователя: роль
            // из тела запроса игнорируется (анти-повышение привилегий).
            Role = UserRoles.User,
            AvatarUrl = null,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        await users.AddAsync(user, ct);

        var (token, _) = tokenService.CreateAccessToken(user.Id, user.Role, user.Login);
        return new AuthResult(user, token);
    }

    /// <inheritdoc />
    public async Task<User> GetCurrentUserAsync(Guid userId, CancellationToken ct) =>
        await users.FindByIdAsync(userId, ct)
        ?? throw new UnauthorizedException(Messages.Unauthorized);

    /// <summary>Переносит ошибки поля; последний текст перезаписывает предыдущий.</summary>
    private static void Merge(
        Dictionary<string, string[]> target,
        IReadOnlyDictionary<string, string[]> source)
    {
        foreach (var (field, messages) in source)
        {
            target[field] = messages;
        }
    }
}

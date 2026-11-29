using System.Security.Cryptography;
using CookBook.Api.Domain.Security;

namespace CookBook.Api.Infrastructure.Security;

/// <summary>
/// PBKDF2-HMAC-SHA256: 210 000 итераций, случайная 16-байтная соль, ключ 32 байта.
/// Новый хеш хранится строкой "pbkdf2-sha256$iterations$salt$key" (base64),
/// как у преподавателя. Старый формат "iterations.salt.key" поддерживается при
/// проверке, чтобы уже существующие хеши не сломались. Открытый пароль нигде
/// не сохраняется.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    /// <summary>Маркер алгоритма в хранимой строке.</summary>
    public const string AlgorithmMarker = "pbkdf2-sha256";

    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int MaxIterations = 10_000_000;
    private const int MaxPasswordLength = 128;

    /// <inheritdoc />
    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Derive(password, salt, Iterations, KeySize);

        return $"{AlgorithmMarker}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    /// <inheritdoc />
    public bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)
            || password.Length > MaxPasswordLength)
        {
            return false;
        }

        if (!TryParse(storedHash, out var iterations, out var salt, out var expected))
        {
            return false;
        }

        if (salt.Length == 0 || expected.Length == 0)
        {
            return false;
        }

        var actual = Derive(password, salt, iterations, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] Derive(string password, byte[] salt, int iterations, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(
            password ?? string.Empty,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            length);

    /// <summary>Читает и новый формат с маркером, и старый "iterations.salt.key".</summary>
    private static bool TryParse(
        string stored,
        out int iterations,
        out byte[] salt,
        out byte[] expected)
    {
        iterations = 0;
        salt = [];
        expected = [];

        var parts = stored.Split('$');
        var offset = 0;

        if (parts.Length == 4 && string.Equals(parts[0], AlgorithmMarker, StringComparison.Ordinal))
        {
            offset = 1;
        }
        else if (parts.Length != 3)
        {
            // Обратная совместимость со старым форматом "iterations.salt.key".
            parts = stored.Split('.');
            if (parts.Length != 3)
            {
                return false;
            }
        }

        if (!int.TryParse(parts[offset], out iterations)
            || iterations <= 0
            || iterations > MaxIterations)
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[offset + 1]);
            expected = Convert.FromBase64String(parts[offset + 2]);
        }
        catch (FormatException)
        {
            return false;
        }

        return true;
    }
}

using System.Net;
using System.Net.Http.Json;
using CookBook.Api.Domain;
using CookBook.Api.Presentation.Contracts;

namespace CookBook.Tests;

/// <summary>
/// Интеграционные тесты админ-панели: доступ по роли, список пользователей,
/// блокировка/разблокировка и немедленное действие бана на выданный токен.
/// </summary>
public sealed class AdminApiTests(CookBookFactory factory) : IClassFixture<CookBookFactory>
{
    [Fact]
    public async Task Users_Guest_Returns401_User_Returns403_Admin_Returns200()
    {
        var guest = TestHttp.CreateGuest(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/admin/users")).StatusCode);

        var user = await TestHttp.CreateAuthorizedAsync(factory);
        var forbidden = await user.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var error = await forbidden.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(Messages.Forbidden, error.Message);

        var admin = await TestHttp.CreateAdminAsync(factory);
        var response = await admin.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var users = await response.Content.ReadFromJsonAsync<List<AdminUserDto>>();
        Assert.NotNull(users);
        Assert.Contains(users, u => u.Login == TestHttp.DemoLogin && u.Role == "user" && !u.IsBanned);
        Assert.Contains(users, u => u.Login == TestHttp.AdminLogin && u.Role == "admin");
    }

    [Fact]
    public async Task Ban_BlocksLoginAndExistingCookie_UnbanRestoresAccess()
    {
        var (victim, victimUser) = await RegisterAsync();
        var admin = await TestHttp.CreateAdminAsync(factory);

        var banned = await admin.PatchAsJsonAsync(
            $"/api/v1/admin/users/{victimUser.Id}/ban",
            new { isBanned = true });

        Assert.Equal(HttpStatusCode.OK, banned.StatusCode);

        var bannedUser = await banned.Content.ReadFromJsonAsync<AdminUserDto>();
        Assert.NotNull(bannedUser);
        Assert.True(bannedUser.IsBanned);

        // Новый вход запрещён.
        var login = await TestHttp.CreateGuest(factory).PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = victimUser.Login, password = "secret123" });

        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);

        var loginError = await login.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(loginError);
        Assert.Equal(Messages.UserBanned, loginError.Message);

        // Ранее выданный токен тоже перестаёт работать.
        var me = await victim.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Forbidden, me.StatusCode);

        var meError = await me.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(meError);
        Assert.Equal(Messages.UserBanned, meError.Message);

        // Разблокировка возвращает доступ.
        var unbanned = await admin.PatchAsJsonAsync(
            $"/api/v1/admin/users/{victimUser.Id}/ban",
            new { isBanned = false });

        Assert.Equal(HttpStatusCode.OK, unbanned.StatusCode);

        var meAgain = await victim.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meAgain.StatusCode);
    }

    [Fact]
    public async Task Ban_Self_Returns403()
    {
        var admin = await TestHttp.CreateAdminAsync(factory);
        var me = await admin.GetFromJsonAsync<UserDto>("/api/v1/auth/me");
        Assert.NotNull(me);

        var response = await admin.PatchAsJsonAsync(
            $"/api/v1/admin/users/{me.Id}/ban",
            new { isBanned = true });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(Messages.CannotBanSelf, error.Message);
    }

    [Fact]
    public async Task Ban_MissingUser_Returns404()
    {
        var admin = await TestHttp.CreateAdminAsync(factory);

        var response = await admin.PatchAsJsonAsync(
            $"/api/v1/admin/users/{Guid.NewGuid()}/ban",
            new { isBanned = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(Messages.UserNotFound, error.Message);
    }

    /// <summary>Регистрирует уникального пользователя и возвращает клиент с его cookie.</summary>
    private async Task<(HttpClient Client, UserDto User)> RegisterAsync()
    {
        var client = TestHttp.CreateGuest(factory);
        var login = $"ban-{Guid.NewGuid():N}"[..20];

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Тестовый Пользователь",
            login,
            email = $"{login}@example.com",
            password = "secret123",
        });

        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);

        client.DefaultRequestHeaders.Add("Cookie", TestHttp.ExtractCookie(response));
        return (client, user);
    }
}

using System.Net;
using System.Net.Http.Json;
using CookBook.Api.Domain.Entities;
using CookBook.Api.Presentation.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CookBook.Tests;

/// <summary>Интеграционные тесты аутентификации: регистрация, вход, me, выход, роли.</summary>
public sealed class AuthApiTests(CookBookFactory factory) : IClassFixture<CookBookFactory>
{
    [Fact]
    public async Task Register_Returns201UserAndCookie()
    {
        var client = TestHttp.CreateGuest(factory);
        var login = $"new-{Guid.NewGuid():N}"[..20];
        var email = $"{login}@example.com";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Новый Пользователь",
            login,
            email,
            password = "secret123",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(login, user.Login);
        Assert.Equal(email, user.Email);
        Assert.Equal("Новый Пользователь", user.FullName);
        // Регистрация через API всегда создаёт обычного пользователя.
        Assert.Equal(UserRoles.User, user.Role);
        Assert.Null(user.AvatarUrl);

        var setCookie = response.Headers.GetValues("Set-Cookie").Single().ToLowerInvariant();
        Assert.Contains("httponly", setCookie);
        Assert.Contains("samesite=strict", setCookie);
    }

    [Fact]
    public async Task Register_IgnoresRoleFromBody_AndAlwaysCreatesUser()
    {
        var client = TestHttp.CreateGuest(factory);
        var login = $"role-{Guid.NewGuid():N}"[..20];

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Хитрый Пользователь",
            login,
            email = $"{login}@example.com",
            password = "secret123",
            role = UserRoles.Admin,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(UserRoles.User, user.Role);
    }

    [Fact]
    public async Task Register_WithTakenEmail_Returns409()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Мария Козлова",
            login = $"taken-{Guid.NewGuid():N}"[..20],
            email = "DEMO@kulibook.ru ",
            password = "demo123",
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Пользователь с таким email уже существует", error.Message);
    }

    [Fact]
    public async Task Register_WithTakenLogin_Returns409()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Мария Козлова",
            login = " DEMO ",
            email = $"unique-{Guid.NewGuid():N}@example.com",
            password = "demo123",
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Пользователь с таким логином уже существует", error.Message);
    }

    [Fact]
    public async Task Register_WithInvalidFields_Returns400WithFieldErrors()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "А",
            login = "!",
            email = "битый-email",
            password = "12345",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Данные заполнены неверно", error.Message);
        Assert.NotNull(error.Errors);
        Assert.Equal("Имя — не менее 2 символов", error.Errors["name"]);
        Assert.Equal("Логин — не менее 3 символов", error.Errors["login"]);
        Assert.Equal("Введите корректный email", error.Errors["email"]);
        Assert.Equal("Пароль должен содержать не менее 6 символов", error.Errors["password"]);
    }

    [Fact]
    public async Task Login_Demo_Returns200User()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            login = TestHttp.DemoLogin,
            password = TestHttp.DemoPassword,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal("demo", user.Login);
        Assert.Equal("Мария Козлова", user.FullName);
        Assert.Equal("demo@kulibook.ru", user.Email);
        Assert.Equal(UserRoles.User, user.Role);
        Assert.True(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_Admin_Returns200Admin()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            login = TestHttp.AdminLogin,
            password = TestHttp.AdminPassword,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal("admin", user.Login);
        Assert.Equal("Иван Зорин", user.FullName);
        Assert.Equal(UserRoles.Admin, user.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            login = TestHttp.DemoLogin,
            password = "wrong-password",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Неверный логин или пароль", error.Message);
    }

    [Fact]
    public async Task Login_UnknownLogin_Returns401()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            login = "nobody",
            password = "whatever",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutCookie_Returns401()
    {
        var client = TestHttp.CreateGuest(factory);

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Требуется вход", error.Message);
    }

    [Fact]
    public async Task Me_WithCookie_ReturnsCurrentUserWithRole()
    {
        var client = await TestHttp.CreateAuthorizedAsync(factory);

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(TestHttp.DemoLogin, user.Login);
        Assert.Equal(UserRoles.User, user.Role);
    }

    [Fact]
    public async Task Logout_Returns204AndClearsCookie()
    {
        // Клиент с CookieContainer: удаление cookie сервером должно реально её убрать.
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            login = TestHttp.DemoLogin,
            password = TestHttp.DemoPassword,
        });
        login.EnsureSuccessStatusCode();

        var logout = await client.PostAsync("/api/v1/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var me = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}

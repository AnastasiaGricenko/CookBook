using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CookBook.Tests;

/// <summary>
/// Хелперы HTTP-тестов: гостевой клиент и клиенты с cookie демо-пользователей.
/// Cookie ставится заголовком вручную — так тест не зависит от CookieContainer.
/// </summary>
internal static class TestHttp
{
    public const string DemoLogin = "demo";
    public const string DemoPassword = "demo123";
    public const string AdminLogin = "admin";
    public const string AdminPassword = "admin123";

    /// <summary>Клиент без cookie (гость).</summary>
    public static HttpClient CreateGuest(CookBookFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    /// <summary>Клиент с cookie демо-пользователя.</summary>
    public static Task<HttpClient> CreateAuthorizedAsync(CookBookFactory factory) =>
        CreateAuthorizedAsync(factory, DemoLogin, DemoPassword);

    /// <summary>Клиент с cookie администратора.</summary>
    public static Task<HttpClient> CreateAdminAsync(CookBookFactory factory) =>
        CreateAuthorizedAsync(factory, AdminLogin, AdminPassword);

    /// <summary>Клиент с cookie пользователя по логину и паролю.</summary>
    public static async Task<HttpClient> CreateAuthorizedAsync(
        CookBookFactory factory,
        string login,
        string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login, password });

        response.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Add("Cookie", ExtractCookie(response));
        return client;
    }

    /// <summary>Достаёт пару "имя=значение" из первого Set-Cookie.</summary>
    public static string ExtractCookie(HttpResponseMessage response)
    {
        var setCookie = response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.First()
            : throw new InvalidOperationException("Ответ не содержит Set-Cookie.");

        return setCookie.Split(';')[0];
    }
}

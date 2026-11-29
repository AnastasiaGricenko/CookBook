using System.Net;
using System.Net.Http.Json;
using CookBook.Api.Domain;
using CookBook.Api.Presentation.Contracts;

namespace CookBook.Tests;

/// <summary>
/// Интеграционные тесты редактирования рецептов: автор меняет свой рецепт,
/// обычный пользователь не может чужой, администратор может любой.
/// </summary>
public sealed class EditRecipesApiTests(CookBookFactory factory) : IClassFixture<CookBookFactory>
{
    [Fact]
    public async Task Update_Guest_Returns401()
    {
        var guest = TestHttp.CreateGuest(factory);

        var response = await guest.PutAsJsonAsync(
            $"/api/v1/recipes/{TestData.RecipeId(1)}",
            Payload());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Update_OwnRecipe_Returns200()
    {
        var author = await TestHttp.CreateAuthorizedAsync(factory);
        var recipe = await CreateAsync(author, "Рецепт автора");

        var response = await author.PutAsJsonAsync(
            $"/api/v1/recipes/{recipe.Id}",
            Payload("Обновлённый автором"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<RecipeDto>();
        Assert.NotNull(updated);
        Assert.Equal(recipe.Id, updated.Id);
        Assert.Equal("Обновлённый автором", updated.Title);
        Assert.Equal(recipe.AuthorId, updated.AuthorId);
        Assert.Equal(recipe.Author, updated.Author);
    }

    [Fact]
    public async Task Update_SomeoneElsesRecipe_Returns403()
    {
        var author = await TestHttp.CreateAuthorizedAsync(factory);
        var recipe = await CreateAsync(author, "Чужой рецепт");

        var stranger = await RegisterAsync();

        var response = await stranger.PutAsJsonAsync(
            $"/api/v1/recipes/{recipe.Id}",
            Payload("Попытка изменить чужое"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(Messages.RecipeEditForbidden, error.Message);

        // Рецепт не изменился.
        var stored = await stranger.GetFromJsonAsync<RecipeDto>($"/api/v1/recipes/{recipe.Id}");
        Assert.NotNull(stored);
        Assert.Equal("Чужой рецепт", stored.Title);
    }

    [Fact]
    public async Task Update_AsAdmin_AnyRecipe_Returns200()
    {
        var author = await TestHttp.CreateAuthorizedAsync(factory);
        var recipe = await CreateAsync(author, "Рецепт для модерации");

        var admin = await TestHttp.CreateAdminAsync(factory);

        var response = await admin.PutAsJsonAsync(
            $"/api/v1/recipes/{recipe.Id}",
            Payload("Отредактировано администратором"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<RecipeDto>();
        Assert.NotNull(updated);
        Assert.Equal("Отредактировано администратором", updated.Title);
        // Автор остаётся прежним.
        Assert.Equal(recipe.AuthorId, updated.AuthorId);
        Assert.Equal("Мария Козлова", updated.Author);
    }

    [Fact]
    public async Task Update_Missing_Returns404()
    {
        var admin = await TestHttp.CreateAdminAsync(factory);

        var response = await admin.PutAsJsonAsync(
            $"/api/v1/recipes/{Guid.NewGuid()}",
            Payload());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_InvalidPayload_Returns400()
    {
        var author = await TestHttp.CreateAuthorizedAsync(factory);
        var recipe = await CreateAsync(author, "Рецепт с ошибкой");

        var response = await author.PutAsJsonAsync(
            $"/api/v1/recipes/{recipe.Id}",
            Payload(title: "  ", description: "  "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.NotNull(error.Errors);
        Assert.Equal("Заполните поле", error.Errors["title"]);
        Assert.Equal("Заполните поле", error.Errors["description"]);
    }

    private async Task<RecipeDto> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/v1/recipes", Payload(title));
        response.EnsureSuccessStatusCode();

        var recipe = await response.Content.ReadFromJsonAsync<RecipeDto>();
        Assert.NotNull(recipe);
        return recipe;
    }

    private async Task<HttpClient> RegisterAsync()
    {
        var client = TestHttp.CreateGuest(factory);
        var login = $"edit-{Guid.NewGuid():N}"[..20];

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Второй Пользователь",
            login,
            email = $"{login}@example.com",
            password = "secret123",
        });

        response.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Add("Cookie", TestHttp.ExtractCookie(response));
        return client;
    }

    private static Dictionary<string, object?> Payload(
        string title = "Тестовый рецепт",
        string description = "Описание тестового рецепта.") =>
        new()
        {
            ["title"] = title,
            ["imageUrl"] = "/assets/borsch.png",
            ["timeMinutes"] = 30,
            ["description"] = description,
            ["servings"] = 2,
            ["difficulty"] = "Средняя",
            ["nutrition"] = new Dictionary<string, int>
            {
                ["kcal"] = 100,
                ["protein"] = 10,
                ["fat"] = 5,
                ["carbs"] = 8,
            },
            ["ingredients"] = new List<Dictionary<string, string>>
            {
                new() { ["name"] = "Соль", ["amount"] = "1 г" },
            },
            ["seasonings"] = new List<string> { "соль" },
            ["steps"] = new List<Dictionary<string, string>>
            {
                new() { ["title"] = "Шаг", ["text"] = "Смешайте ингредиенты." },
            },
            ["tags"] = new List<string> { "тест" },
        };
}

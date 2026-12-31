using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Product.Application.Categories;
using Product.Domain.Categories;
using Product.Persistence.Configurations.SqlServer;

namespace Product.Tests;

[Collection(ApiCollection.Name)]
public class CategoriesTests(ApiFixture api)
{
    private const string Url = "/api/categories";
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Create_returns_location_of_the_new_active_category()
    {
        var response = await Post("  Bebidas ", "Sucos");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await _client.GetFromJsonAsync<CategoryResponse>(response.Headers.Location);
        Assert.Equal(("Bebidas", "Sucos", true), (category!.Name, category.Description, category.IsActive));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Create_without_name_returns_400_for_the_field(string? name)
    {
        var response = await Post(name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Name", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Duplicate_name_returns_409_on_create_and_update()
    {
        await Create("Livros");
        var other = await Create("Revistas");

        Assert.Equal(HttpStatusCode.Conflict, (await Post("LIVROS")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Put(other.Id, "Livros")).StatusCode);
    }

    [Fact]
    public async Task Update_changes_only_the_category_in_the_route()
    {
        var category = await Create("Moveis");
        var untouched = await Create("Jardim");

        var response = await _client.PutAsJsonAsync($"{Url}/{category.Id}", new { Id = untouched.Id, Name = "Móveis novos" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Móveis novos", (await Get(category.Id))!.Name);
        Assert.Equal("Jardim", (await Get(untouched.Id))!.Name);
    }

    [Fact]
    public async Task Deactivated_category_leaves_the_active_list_until_reactivated()
    {
        var category = await Create("Brinquedos");

        await Patch(category.Id, "deactivate");
        Assert.DoesNotContain(await List("?isActive=true"), c => c.Id == category.Id);
        Assert.Contains(await List("?isActive=false"), c => c.Id == category.Id);
        Assert.Contains(await List(""), c => c.Id == category.Id);

        await Patch(category.Id, "activate");
        Assert.Contains(await List("?isActive=true"), c => c.Id == category.Id);
    }

    [Fact]
    public async Task List_comes_from_the_cache_until_a_category_changes()
    {
        var category = await Create("Papelaria");
        await List("");

        // Altera por fora da API: se a lista fosse ao banco, o nome novo apareceria.
        using var scope = api.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Category>()
            .Where(c => c.Id == category.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.Name, "Por fora"));
        Assert.Contains(await List(""), c => c.Name == "Papelaria");

        (await Put(category.Id, "Papelaria nova")).EnsureSuccessStatusCode();
        Assert.Contains(await List(""), c => c.Name == "Papelaria nova");
    }

    [Fact]
    public async Task Unknown_id_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Put(999999, "Nada")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PatchAsync($"{Url}/999999/deactivate", null)).StatusCode);
    }

    private Task<HttpResponseMessage> Post(string? name, string? description = null) =>
        _client.PostAsJsonAsync(Url, new { Name = name, Description = description });

    private Task<HttpResponseMessage> Put(int id, string name) =>
        _client.PutAsJsonAsync($"{Url}/{id}", new { Name = name });

    private async Task<CategoryResponse> Create(string name) =>
        (await (await Post(name)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CategoryResponse>())!;

    private Task<CategoryResponse?> Get(int id) => _client.GetFromJsonAsync<CategoryResponse>($"{Url}/{id}");

    private async Task<List<CategoryResponse>> List(string filter) =>
        (await _client.GetFromJsonAsync<List<CategoryResponse>>(Url + filter))!;

    private async Task Patch(int id, string action) =>
        (await _client.PatchAsync($"{Url}/{id}/{action}", null)).EnsureSuccessStatusCode();
}

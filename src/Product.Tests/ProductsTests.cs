using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Product.Application.Categories;
using Product.Application.Common;
using Product.Application.Products;

namespace Product.Tests;

[Collection(ApiCollection.Name)]
public class ProductsTests(ApiFixture api)
{
    private const string Url = "/api/products";
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Create_returns_location_of_the_new_active_product()
    {
        var category = await CreateCategory();
        var sku = Unique();

        var response = await Post(new { Name = " Caneca ", Sku = sku, Price = 29.90m, CategoryId = category.Id });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.Equal(new ProductResponse(created!.Id, "Caneca", null, sku, 29.90m, category.Id, category.Name, true, 0, 0), created);
        Assert.Equal(created, await _client.GetFromJsonAsync<ProductResponse>(response.Headers.Location));
    }

    [Theory]
    [InlineData("", "SKU", 10, "Name")]
    [InlineData("Nome", " ", 10, "Sku")]
    [InlineData("Nome", "SKU", 0, "Price")]
    [InlineData("Nome", "SKU", -1, "Price")]
    [InlineData("Nome", "SKU", 1.999, "Price")]
    public async Task Invalid_field_returns_400_for_that_field(string name, string sku, decimal price, string field)
    {
        var category = await CreateCategory();

        await AssertInvalid(await Post(new { Name = name, Sku = sku, Price = price, CategoryId = category.Id }), field);
    }

    [Fact]
    public async Task Only_active_categories_accept_products_but_existing_ones_stay_editable()
    {
        var inactive = await CreateCategory();
        var product = await Create(inactive.Id);
        var other = await Create((await CreateCategory()).Id);
        (await _client.PatchAsync($"/api/categories/{inactive.Id}/deactivate", null)).EnsureSuccessStatusCode();

        await AssertInvalid(await Post(Body(inactive.Id)), "CategoryId");
        await AssertInvalid(await Post(Body(999999)), "CategoryId");
        await AssertInvalid(await Put(other.Id, Body(inactive.Id)), "CategoryId");
        Assert.Equal(HttpStatusCode.NoContent, (await Put(product.Id, Body(inactive.Id))).StatusCode);
    }

    [Fact]
    public async Task Duplicate_sku_returns_409_on_create_and_update()
    {
        var category = await CreateCategory();
        var first = await Create(category.Id);
        var second = await Create(category.Id);
        var body = new { Name = "Outro", Sku = first.Sku.ToUpperInvariant(), Price = 1m, CategoryId = category.Id };

        Assert.Equal(HttpStatusCode.Conflict, (await Post(body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Put(second.Id, body)).StatusCode);
    }

    [Fact]
    public async Task Update_changes_all_fields()
    {
        var product = await Create((await CreateCategory()).Id);
        var category = await CreateCategory();
        var sku = Unique();

        var response = await Put(product.Id,
            new { Name = "Novo", Description = "Desc", Sku = sku, Price = 5.5m, CategoryId = category.Id });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(new ProductResponse(product.Id, "Novo", "Desc", sku, 5.5m, category.Id, category.Name, true, 0, 0),
            await _client.GetFromJsonAsync<ProductResponse>($"{Url}/{product.Id}"));
    }

    [Fact]
    public async Task List_paginates_in_name_order_with_total()
    {
        var category = await CreateCategory();
        foreach (var name in new[] { "C", "A", "B" })
            await Create(category.Id, name);

        var first = await List($"?categoryId={category.Id}&pageSize=2");
        var second = await List($"?categoryId={category.Id}&pageSize=2&page=2");

        Assert.Equal(["A", "B"], first.Items.Select(p => p.Name));
        Assert.Equal(["C"], second.Items.Select(p => p.Name));
        Assert.Equal((3, 3), (first.TotalCount, second.TotalCount));
    }

    [Fact]
    public async Task List_filters_by_search_and_status()
    {
        var category = await CreateCategory();
        var shirt = await Create(category.Id, "Camisa 100% algodão");
        var pants = await Create(category.Id, "Calça");
        var filter = $"?categoryId={category.Id}";

        Assert.Equal([shirt.Id], (await List($"{filter}&search=camisa")).Items.Select(p => p.Id));
        Assert.Equal([pants.Id], (await List($"{filter}&search={pants.Sku}")).Items.Select(p => p.Id));
        // "%" é texto digitado pelo usuário, não curinga do LIKE.
        Assert.Equal([shirt.Id], (await List($"{filter}&search=%25")).Items.Select(p => p.Id));

        (await _client.PatchAsync($"{Url}/{shirt.Id}/deactivate", null)).EnsureSuccessStatusCode();
        Assert.Equal([pants.Id], (await List($"{filter}&isActive=true")).Items.Select(p => p.Id));

        (await _client.PatchAsync($"{Url}/{shirt.Id}/activate", null)).EnsureSuccessStatusCode();
        Assert.Equal(2, (await List($"{filter}&isActive=true")).TotalCount);
    }

    [Theory]
    [InlineData("?page=0", "Page")]
    [InlineData("?page=2147483647", "Page")]
    [InlineData("?pageSize=101", "PageSize")]
    public async Task Invalid_paging_returns_400(string filter, string field)
    {
        await AssertInvalid(await _client.GetAsync(Url + filter), field);
    }

    [Fact]
    public async Task Unknown_id_returns_404()
    {
        var category = await CreateCategory();

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Put(999999, Body(category.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PatchAsync($"{Url}/999999/activate", null)).StatusCode);
    }

    private static string Unique() => Guid.NewGuid().ToString("N");

    private static object Body(int categoryId, string name = "Produto") =>
        new { Name = name, Sku = Unique(), Price = 10m, CategoryId = categoryId };

    private Task<HttpResponseMessage> Post(object body) => _client.PostAsJsonAsync(Url, body);

    private Task<HttpResponseMessage> Put(int id, object body) => _client.PutAsJsonAsync($"{Url}/{id}", body);

    private async Task<ProductResponse> Create(int categoryId, string name = "Produto") =>
        (await (await Post(Body(categoryId, name))).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<ProductResponse>())!;

    private async Task<CategoryResponse> CreateCategory() =>
        (await (await _client.PostAsJsonAsync("/api/categories", new { Name = Unique() }))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CategoryResponse>())!;

    private async Task<PagedResponse<ProductResponse>> List(string filter) =>
        (await _client.GetFromJsonAsync<PagedResponse<ProductResponse>>(Url + filter))!;

    private static async Task AssertInvalid(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([field], problem!.Errors.Keys);
    }
}

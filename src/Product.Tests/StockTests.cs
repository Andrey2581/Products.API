using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Product.Application.Categories;
using Product.Application.Common;
using Product.Application.Products;
using Product.Application.Stock;
using Product.Application.Stock.Queries;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;
using Product.Domain.Products;

namespace Product.Tests;

[Collection(ApiCollection.Name)]
public class StockTests(ApiFixture api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Movements_update_the_balance_and_are_kept_in_history()
    {
        var id = await CreateProduct();

        await Moved(id, "Entry", 10, "Compra");
        await Moved(id, "Exit", 3);
        var last = await Moved(id, "Adjustment", 5, "Contagem");

        Assert.Equal((StockMovementType.Adjustment, -2, 5), (last.Type, last.Change, last.Balance));
        Assert.Equal(5, (await GetProduct(id)).StockQuantity);
        var history = await History(id);
        Assert.Equal([(-2, 5), (-3, 7), (10, 10)], history.Items.Select(m => (m.Change, m.Balance)));
        Assert.Equal("Compra", history.Items[2].Reason);
        Assert.Equal(TimeSpan.Zero, history.Items[0].CreatedAt.Offset);
    }

    [Fact]
    public async Task Movement_records_the_logged_user_and_ignores_the_one_in_the_body()
    {
        var id = await CreateProduct();

        (await _client.PostAsJsonAsync($"/api/products/{id}/stock/movements",
            new { Type = "Entry", Quantity = 1, UserId = 999, UserName = "Outro" })).EnsureSuccessStatusCode();

        var movement = Assert.Single((await History(id)).Items);
        Assert.Equal((ApiFixture.UserId, ApiFixture.UserName), (movement.UserId, movement.UserName));
    }

    [Fact]
    public async Task Recent_lists_the_last_five_of_all_products_newest_first()
    {
        var (first, second) = (await CreateProduct(), await CreateProduct());
        for (var quantity = 1; quantity <= 3; quantity++)
        {
            await Moved(first, "Entry", quantity);
            await Moved(second, "Entry", quantity * 10);
        }

        var recent = await _client.GetFromJsonAsync<List<RecentStockMovementResponse>>(
            "/api/products/stock/movements/recent");

        Assert.Equal([(second, 30), (first, 3), (second, 20), (first, 2), (second, 10)],
            recent!.Select(m => (m.ProductId, m.Change)));
        Assert.Equal(("Produto", ApiFixture.UserName), (recent![0].ProductName, recent[0].UserName));
    }

    [Fact]
    public async Task Exit_above_the_balance_returns_409_and_changes_nothing()
    {
        var id = await CreateProduct();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(id, "Exit", 1)).StatusCode);
        await Moved(id, "Entry", 2);

        Assert.Equal(HttpStatusCode.Conflict, (await Move(id, "Exit", 3)).StatusCode);

        Assert.Equal(2, (await GetProduct(id)).StockQuantity);
        Assert.Equal(1, (await History(id)).TotalCount);
    }

    [Theory]
    [InlineData("Entry", 0, null, "Quantity")]
    [InlineData("Exit", -1, null, "Quantity")]
    [InlineData("Adjustment", -1, "Contagem", "Quantity")]
    [InlineData("Adjustment", null, "Contagem", "Quantity")]
    [InlineData("Adjustment", 1, null, "Reason")]
    [InlineData(null, 1, "x", "Type")]
    public async Task Invalid_movement_returns_400_for_the_field(string? type, int? quantity, string? reason, string field)
    {
        var id = await CreateProduct();
        object body = type is null ? new { quantity, reason } : new { type, quantity, reason };

        var response = await _client.PostAsJsonAsync($"/api/products/{id}/stock/movements", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([field], problem!.Errors.Keys);
    }

    [Fact]
    public async Task Balance_above_the_int_limit_is_rejected()
    {
        var id = await CreateProduct();
        await Moved(id, "Entry", int.MaxValue);

        Assert.Equal(HttpStatusCode.BadRequest, (await Move(id, "Entry", 1)).StatusCode);
    }

    [Fact]
    public async Task Stale_balance_cannot_be_saved()
    {
        var id = await CreateProduct();
        await Moved(id, "Entry", 5);
        using var firstScope = api.Services.CreateScope();
        using var secondScope = api.Services.CreateScope();
        var first = await Load(firstScope, id);
        var second = await Load(secondScope, id);
        first.MoveStock(StockMovementType.Exit, 4, null, ApiFixture.UserId, ApiFixture.UserName);
        second.MoveStock(StockMovementType.Exit, 4, null, ApiFixture.UserId, ApiFixture.UserName);

        await Save(firstScope);
        await Assert.ThrowsAsync<ConcurrencyException>(() => Save(secondScope));

        Assert.Equal(1, (await GetProduct(id)).StockQuantity);
    }

    [Fact]
    public async Task Simultaneous_exits_never_sell_more_than_the_balance()
    {
        var id = await CreateProduct();
        await Moved(id, "Entry", 5);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Move(id, "Exit", 1)));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var sold = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        Assert.InRange(sold, 1, 5);
        Assert.Equal(5 - sold, (await GetProduct(id)).StockQuantity);
        Assert.Equal(1 + sold, (await History(id)).TotalCount);
    }

    [Fact]
    public async Task Low_stock_filter_lists_products_below_the_minimum()
    {
        var category = await CreateCategory();
        var low = await CreateProduct(category);
        var atMinimum = await CreateProduct(category);
        var withoutStock = await CreateProduct(category);
        await SetMinimum(low, 5);
        await Moved(low, "Entry", 4);
        await SetMinimum(atMinimum, 5);
        await Moved(atMinimum, "Entry", 5);

        Assert.Equal([low], await LowStock(category, true));
        Assert.Equal([atMinimum, withoutStock], await LowStock(category, false));
        Assert.Equal(5, (await GetProduct(low)).MinimumStock);
    }

    [Fact]
    public async Task Minimum_must_be_informed_and_not_negative()
    {
        var id = await CreateProduct();
        var url = $"/api/products/{id}/stock/minimum";

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync(url, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync(url, new { MinimumQuantity = -1 })).StatusCode);
    }

    [Fact]
    public async Task Unknown_product_returns_404()
    {
        const string url = "/api/products/999999/stock";

        Assert.Equal(HttpStatusCode.NotFound, (await Move(999999, "Entry", 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{url}/movements")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PutAsJsonAsync($"{url}/minimum", new { MinimumQuantity = 1 })).StatusCode);
    }

    private static Task<ProductItem> Load(IServiceScope scope, int id) =>
        scope.ServiceProvider.GetRequiredService<IGenericRepositoryQuery>()
            .Query<ProductItem>(p => p.Stock!).SingleAsync(p => p.Id == id);

    private static Task Save(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IRepository<ProductItem>>().SaveChangesAsync();

    private Task<HttpResponseMessage> Move(int id, string type, int quantity, string? reason = null) =>
        _client.PostAsJsonAsync($"/api/products/{id}/stock/movements", new { type, quantity, reason });

    private async Task<StockMovementResponse> Moved(int id, string type, int quantity, string? reason = null) =>
        (await (await Move(id, type, quantity, reason)).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<StockMovementResponse>())!;

    private async Task SetMinimum(int id, int minimum) =>
        (await _client.PutAsJsonAsync($"/api/products/{id}/stock/minimum", new { MinimumQuantity = minimum }))
            .EnsureSuccessStatusCode();

    private async Task<ProductResponse> GetProduct(int id) =>
        (await _client.GetFromJsonAsync<ProductResponse>($"/api/products/{id}"))!;

    private async Task<PagedResponse<StockMovementResponse>> History(int id) =>
        (await _client.GetFromJsonAsync<PagedResponse<StockMovementResponse>>($"/api/products/{id}/stock/movements"))!;

    private async Task<IEnumerable<int>> LowStock(int categoryId, bool lowStock) =>
        (await _client.GetFromJsonAsync<PagedResponse<ProductResponse>>(
            $"/api/products?categoryId={categoryId}&lowStock={lowStock}"))!.Items.Select(p => p.Id);

    private async Task<int> CreateCategory() =>
        (await (await _client.PostAsJsonAsync("/api/categories", new { Name = Guid.NewGuid().ToString("N") }))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CategoryResponse>())!.Id;

    private async Task<int> CreateProduct(int? categoryId = null) =>
        (await (await _client.PostAsJsonAsync("/api/products", new
            {
                Name = "Produto", Sku = Guid.NewGuid().ToString("N"), Price = 10m,
                CategoryId = categoryId ?? await CreateCategory()
            }))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<ProductResponse>())!.Id;
}

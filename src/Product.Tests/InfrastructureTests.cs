using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Product.Api.Configurations.Security;
using Product.Application.Categories;
using Product.Persistence.Configurations.SqlServer;

namespace Product.Tests;

[Collection(ApiCollection.Name)]
public class InfrastructureTests(ApiFixture api)
{
    [Fact]
    public async Task Health_is_public_and_reports_healthy()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;

        Assert.Equal("Healthy", await client.GetStringAsync("/health"));
    }

    [Fact]
    public async Task Application_login_cannot_change_the_schema()
    {
        using var scope = api.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<DataContext>().Database;

        await Assert.ThrowsAsync<SqlException>(() => database.ExecuteSqlRawAsync("CREATE TABLE Invasao (Id int)"));
        await Assert.ThrowsAsync<SqlException>(() => database.ExecuteSqlRawAsync("DROP TABLE Products"));
    }

    [Theory]
    [InlineData("ConnectionStrings:App")]
    [InlineData("ConnectionStrings:Redis")]
    [InlineData("Jwt:PublicKey")]
    public void Missing_setting_stops_the_startup_and_is_named(string name)
    {
        using var factory = api.WithWebHostBuilder(builder => builder.UseSetting(name, ""));

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(name, exception.ToString());
    }

    [Fact]
    public async Task Without_redis_the_api_keeps_reading_and_writing()
    {
        using var factory = api.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Redis", "127.0.0.1:1"));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = api.Bearer(Permissions.All);

        foreach (var name in new[] { "Sem redis 1", "Sem redis 2" })
        {
            var response = await client.PostAsJsonAsync("/api/categories", new { Name = name });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var categories = await client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories");
            Assert.Contains(categories!, c => c.Name == name);
        }

        Assert.Equal("Degraded", await client.GetStringAsync("/health"));
    }
}

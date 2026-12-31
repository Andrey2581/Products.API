using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Product.Api.Configurations.Security;
using Product.Persistence.Configurations.SqlServer;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace Product.Tests;

// Sobe um SQL Server e um Redis descartáveis: os testes nunca tocam no banco de desenvolvimento.
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int UserId = 42;
    public const string UserName = "José da Silva";

    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    private const string DatabasePassword = "Senha-de-teste-1";

    private readonly MsSqlContainer _database =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:8-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fora de "Development" o user-secrets não é carregado.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:App", ConnectionAs("product_app"));
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
        builder.UseSetting("Jwt:PublicKey", Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo()));
    }

    // Por padrão os clientes de teste têm todas as permissões.
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Authorization = Bearer(Permissions.All);
    }

    // Emite um token igual ao da Authentication.API; os parâmetros opcionais permitem estragá-lo.
    public AuthenticationHeaderValue Bearer(string[] permissions, ECDsa? key = null,
        string issuer = "Authentication.API", string audience = "Ecommerce", int expiresInMinutes = 15)
    {
        var now = DateTime.UtcNow;
        return new AuthenticationHeaderValue("Bearer", new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = now.AddHours(-1),
            Expires = now.AddMinutes(expiresInMinutes),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = UserId.ToString(), ["name"] = UserName, ["permission"] = permissions
            },
            SigningCredentials = new SigningCredentials(new ECDsaSecurityKey(key ?? _key), SecurityAlgorithms.EcdsaSha256)
        }));
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _redis.StartAsync());

        // O mesmo script do docker-compose: prova que a API funciona só com as permissões que ele dá.
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "init.sql"));
        foreach (var name in new[] { "PRODUCT_DB_PASSWORD", "AUTH_DB_PASSWORD", "MIGRATOR_DB_PASSWORD" })
            script = script.Replace($"$({name})", DatabasePassword);
        var init = await _database.ExecScriptAsync(script);
        Assert.True(init.ExitCode == 0, init.Stderr + init.Stdout);

        await using var migrator = new DataContext(
            new DbContextOptionsBuilder<DataContext>().UseSqlServer(ConnectionAs("migrator")).Options);
        await migrator.Database.MigrateAsync();
    }

    private string ConnectionAs(string user) => new SqlConnectionStringBuilder(_database.GetConnectionString())
    {
        InitialCatalog = "ProductDb", UserID = user, Password = DatabasePassword
    }.ConnectionString;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
        await _redis.DisposeAsync();
    }
}

// Um único container para todas as classes de teste da API.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}

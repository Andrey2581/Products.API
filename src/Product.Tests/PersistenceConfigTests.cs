using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Product.Domain.Contracts.Repositories;
using Product.Domain.SeedWorks;
using Product.Persistence.Configurations;

namespace Product.Tests;

public class PersistenceConfigTests
{
    [Fact]
    public void Repository_can_be_resolved()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:App", "Server=unused")])
            .Build();
        using var provider = new ServiceCollection().ConfigurePersistence(configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRepository<TestAggregate>>());
    }

    public class TestAggregate : EntityInt32, IAggregateRoot;
}

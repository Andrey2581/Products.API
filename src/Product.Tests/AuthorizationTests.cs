using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Product.Api.Configurations.Security;

namespace Product.Tests;

[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFixture api)
{
    private const string Url = "/api/categories";

    [Fact]
    public void Every_endpoint_requires_the_permission_of_its_controller()
    {
        api.CreateClient();
        var endpoints = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null).ToList();

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
        {
            var controller = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()!.ControllerName.ToLowerInvariant();
            var isGet = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains("GET");
            var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).OfType<string>();

            Assert.Equal([$"{controller}.{(isGet ? "view" : "edit")}"], policies);
            Assert.Null(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
        });
    }

    [Fact]
    public async Task Only_the_required_permission_opens_the_endpoint()
    {
        var others = Permissions.All.Except([Permissions.CategoriesView]).ToArray();

        Assert.Equal(HttpStatusCode.Unauthorized, await Get(null));
        Assert.Equal(HttpStatusCode.Forbidden, await Get(api.Bearer([])));
        Assert.Equal(HttpStatusCode.Forbidden, await Get(api.Bearer(others)));
        Assert.Equal(HttpStatusCode.OK, await Get(api.Bearer([Permissions.CategoriesView])));
    }

    [Fact]
    public async Task Invalid_tokens_are_rejected()
    {
        using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        Assert.Equal(HttpStatusCode.Unauthorized, await Get(api.Bearer(Permissions.All, key: otherKey)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(api.Bearer(Permissions.All, issuer: "Outra")));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(api.Bearer(Permissions.All, audience: "Outra")));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(api.Bearer(Permissions.All, expiresInMinutes: -5)));
    }

    private async Task<HttpStatusCode> Get(AuthenticationHeaderValue? authorization)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = authorization;
        return (await client.GetAsync(Url)).StatusCode;
    }
}

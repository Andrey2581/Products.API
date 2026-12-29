using FluentResults;
using Microsoft.AspNetCore.Mvc;
using Product.Api.Controllers;
using Product.Domain.Errors;

namespace Product.Tests;

public class ProductBaseControllerTests
{
    private readonly TestController _controller = new();

    public static TheoryData<IError, int> Errors => new()
    {
        { new NotFoundError("x"), 404 },
        { new ConflictError("x"), 409 },
        { new Error("segredo"), 500 }
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public void Error_type_defines_status_code(IError error, int statusCode)
    {
        var response = Assert.IsType<ObjectResult>(_controller.Map(Result.Fail<string>(error)));

        Assert.Equal(statusCode, response.StatusCode);
        Assert.DoesNotContain("segredo", Assert.IsType<ProblemDetails>(response.Value).Detail);
    }

    [Fact]
    public void Validation_errors_are_grouped_by_property()
    {
        var result = Result.Fail<string>([new ValidationError("Name", "a"), new ValidationError("Name", "b")]);

        var response = Assert.IsAssignableFrom<ObjectResult>(_controller.Map(result));

        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Equal(["a", "b"], problem.Errors["Name"]);
    }

    [Fact]
    public void Success_returns_the_value()
    {
        Assert.Equal("ok", Assert.IsType<OkObjectResult>(_controller.Map(Result.Ok("ok"))).Value);
    }

    private class TestController : ProductBaseController
    {
        public IActionResult Map(Result<string> result) => Respond(result);
    }
}

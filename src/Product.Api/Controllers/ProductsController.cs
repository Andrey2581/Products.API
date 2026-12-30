using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Product.Api.Configurations.Security;
using Product.Application.Common;
using Product.Application.Products;
using Product.Application.Products.Commands;
using Product.Application.Products.Queries;
using Product.Domain.Contracts.Mediator;

namespace Product.Api.Controllers;

public class ProductsController(IMediatorHandler mediator) : ProductBaseController
{
    [HttpGet]
    [Authorize(Permissions.ProductsView)]
    [ProducesResponseType<PagedResponse<ProductResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] GetProductsQuery query, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Permissions.ProductsView)]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetProductByIdQuery(id), cancellationToken));
    }

    [HttpPost]
    [Authorize(Permissions.ProductsEdit)]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateProductCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.SendCommand(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : Respond(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Permissions.ProductsEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateProductCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { Id = id }, cancellationToken));
    }

    [HttpPatch("{id:int}/activate")]
    [Authorize(Permissions.ProductsEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(new ChangeProductStatusCommand(id, true), cancellationToken));
    }

    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Permissions.ProductsEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(new ChangeProductStatusCommand(id, false), cancellationToken));
    }
}

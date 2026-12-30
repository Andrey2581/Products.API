using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Product.Api.Configurations.Security;
using Product.Application.Categories;
using Product.Application.Categories.Commands;
using Product.Application.Categories.Queries;
using Product.Domain.Contracts.Mediator;

namespace Product.Api.Controllers;

public class CategoriesController(IMediatorHandler mediator) : ProductBaseController
{
    [HttpGet]
    [Authorize(Permissions.CategoriesView)]
    [ProducesResponseType<List<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(bool? isActive, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetCategoriesQuery(isActive), cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Permissions.CategoriesView)]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetCategoryByIdQuery(id), cancellationToken));
    }

    [HttpPost]
    [Authorize(Permissions.CategoriesEdit)]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCategoryCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.SendCommand(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : Respond(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Permissions.CategoriesEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateCategoryCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { Id = id }, cancellationToken));
    }

    [HttpPatch("{id:int}/activate")]
    [Authorize(Permissions.CategoriesEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(new ChangeCategoryStatusCommand(id, true), cancellationToken));
    }

    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Permissions.CategoriesEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(new ChangeCategoryStatusCommand(id, false), cancellationToken));
    }
}

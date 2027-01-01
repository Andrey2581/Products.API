using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Product.Api.Configurations.Security;
using Product.Application.Common;
using Product.Application.Stock;
using Product.Application.Stock.Commands;
using Product.Application.Stock.Queries;
using Product.Domain.Contracts.Mediator;

namespace Product.Api.Controllers;

[Route("api/products/{productId:int}/stock")]
public class StockController(IMediatorHandler mediator) : ProductBaseController
{
    [HttpGet("movements")]
    [Authorize(Permissions.StockView)]
    [ProducesResponseType<PagedResponse<StockMovementResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMovements(int productId, CancellationToken cancellationToken,
        int page = 1, int pageSize = 20)
    {
        return Respond(await mediator.SendQuery(new GetStockMovementsQuery(productId, page, pageSize), cancellationToken));
    }

    // As últimas de todos os produtos, para o painel inicial.
    [HttpGet("~/api/products/stock/movements/recent")]
    [Authorize(Permissions.StockView)]
    [ProducesResponseType<List<RecentStockMovementResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecentMovements(CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetRecentStockMovementsQuery(), cancellationToken));
    }

    [HttpPost("movements")]
    [Authorize(Permissions.StockEdit)]
    [ProducesResponseType<StockMovementResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Move(int productId, MoveStockCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.SendCommand(
            command with { ProductId = productId, UserId = CurrentUserId, UserName = User.Identity?.Name },
            cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetMovements), new { productId }, result.Value)
            : Respond(result);
    }

    [HttpPut("minimum")]
    [Authorize(Permissions.StockEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetMinimum(int productId, SetMinimumStockCommand command,
        CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { ProductId = productId }, cancellationToken));
    }
}

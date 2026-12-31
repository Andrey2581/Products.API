using System.Text.Json.Serialization;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Product.Application.Products;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;
using Product.Domain.Products;

namespace Product.Application.Stock.Commands;

// Quantity é anulável para que um ajuste sem quantidade seja recusado, e não zere o estoque.
public record MoveStockCommand(StockMovementType Type, int? Quantity, string? Reason)
    : IGenericCommand<StockMovementResponse>
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int ProductId { get; init; }

    // UserId e UserName vêm do token de quem está logado, não do corpo da requisição.
    [JsonIgnore]
    public int UserId { get; init; }

    [JsonIgnore]
    public string? UserName { get; init; }
}

public class MoveStockValidator : AbstractValidator<MoveStockCommand>
{
    public MoveStockValidator()
    {
        RuleFor(m => m.Type).IsInEnum();
        RuleFor(m => m.Quantity).NotNull();
        RuleFor(m => m.Quantity).GreaterThan(0).When(m => m.Type != StockMovementType.Adjustment);
        RuleFor(m => m.Quantity).GreaterThanOrEqualTo(0).When(m => m.Type == StockMovementType.Adjustment);
        RuleFor(m => m.Reason).MaximumLength(StockMovement.ReasonMaxLength);
        RuleFor(m => m.Reason).NotEmpty().When(m => m.Type == StockMovementType.Adjustment);
    }
}

public class MoveStockHandler(IGenericRepositoryQuery query, IRepository<ProductItem> repository)
    : IRequestHandler<MoveStockCommand, Result<StockMovementResponse>>
{
    public async Task<Result<StockMovementResponse>> Handle(MoveStockCommand request, CancellationToken cancellationToken)
    {
        var product = await query.Query<ProductItem>(p => p.Stock!)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);
        if (product is null)
            return Result.Fail(ProductErrors.NotFound);

        var result = product.MoveStock(request.Type, request.Quantity!.Value, request.Reason,
            request.UserId, request.UserName);
        if (result.IsFailed)
            return Result.Fail(result.Errors);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        // Duplicate: duas primeiras movimentações simultâneas do mesmo produto.
        catch (Exception exception) when (exception is ConcurrencyException or DuplicateRecordException)
        {
            return Result.Fail(StockErrors.ChangedMeanwhile);
        }

        var movement = result.Value;
        return new StockMovementResponse(movement.Id, movement.Type, movement.Change, movement.Balance,
            movement.Reason, movement.UserId, movement.UserName, movement.CreatedAt);
    }
}

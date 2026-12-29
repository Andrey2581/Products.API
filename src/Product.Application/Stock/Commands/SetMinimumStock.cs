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

public record SetMinimumStockCommand(int? MinimumQuantity) : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int ProductId { get; init; }
}

public class SetMinimumStockValidator : AbstractValidator<SetMinimumStockCommand>
{
    public SetMinimumStockValidator()
    {
        RuleFor(m => m.MinimumQuantity).NotNull().GreaterThanOrEqualTo(0);
    }
}

public class SetMinimumStockHandler(IGenericRepositoryQuery query, IRepository<ProductItem> repository)
    : IRequestHandler<SetMinimumStockCommand, Result>
{
    public async Task<Result> Handle(SetMinimumStockCommand request, CancellationToken cancellationToken)
    {
        var product = await query.Query<ProductItem>(p => p.Stock!)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);
        if (product is null)
            return Result.Fail(ProductErrors.NotFound);

        product.SetMinimumStock(request.MinimumQuantity!.Value);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is ConcurrencyException or DuplicateRecordException)
        {
            return Result.Fail(StockErrors.ChangedMeanwhile);
        }

        return Result.Ok();
    }
}

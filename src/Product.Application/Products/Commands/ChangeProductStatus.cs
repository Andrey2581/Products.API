using FluentResults;
using MediatR;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Products;

namespace Product.Application.Products.Commands;

public record ChangeProductStatusCommand(int Id, bool IsActive) : IGenericCommand;

public class ChangeProductStatusHandler(IRepository<ProductItem> repository)
    : IRequestHandler<ChangeProductStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeProductStatusCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id);
        if (product is null)
            return Result.Fail(ProductErrors.NotFound);

        product.ChangeStatus(request.IsActive);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}

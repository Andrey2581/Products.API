using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Products;

namespace Product.Application.Products.Queries;

public record GetProductByIdQuery(int Id) : IGenericQuery<ProductResponse>;

public class GetProductByIdHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetProductByIdQuery, Result<ProductResponse>>
{
    public async Task<Result<ProductResponse>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await repository.QueryAsNoTracking<ProductItem>()
            .Where(p => p.Id == request.Id)
            .Select(ProductResponse.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return product is null ? Result.Fail(ProductErrors.NotFound) : product;
    }
}

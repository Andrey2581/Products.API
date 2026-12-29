using FluentResults;
using FluentValidation;
using MediatR;
using Product.Domain.Categories;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;
using Product.Domain.Products;

namespace Product.Application.Products.Commands;

public record CreateProductCommand(string Name, string? Description, string Sku, decimal Price, int CategoryId)
    : IGenericCommand<ProductResponse>;

public class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(p => p.Name).ProductName();
        RuleFor(p => p.Description).ProductDescription();
        RuleFor(p => p.Sku).ProductSku();
        RuleFor(p => p.Price).ProductPrice();
    }
}

public class CreateProductHandler(IRepository<ProductItem> repository, IRepository<Category> categories)
    : IRequestHandler<CreateProductCommand, Result<ProductResponse>>
{
    public async Task<Result<ProductResponse>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(request.CategoryId);
        if (category is not { IsActive: true })
            return Result.Fail(ProductErrors.InvalidCategory);

        var product = new ProductItem(request.Name, request.Description, request.Sku, request.Price, category.Id);
        await repository.AddAsync(product);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(ProductErrors.DuplicateSku);
        }

        return new ProductResponse(product.Id, product.Name, product.Description, product.Sku, product.Price,
            category.Id, category.Name, product.IsActive, StockQuantity: 0, MinimumStock: 0);
    }
}

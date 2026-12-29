using System.Text.Json.Serialization;
using FluentResults;
using FluentValidation;
using MediatR;
using Product.Domain.Categories;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;
using Product.Domain.Products;

namespace Product.Application.Products.Commands;

public record UpdateProductCommand(string Name, string? Description, string Sku, decimal Price, int CategoryId)
    : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int Id { get; init; }
}

public class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(p => p.Name).ProductName();
        RuleFor(p => p.Description).ProductDescription();
        RuleFor(p => p.Sku).ProductSku();
        RuleFor(p => p.Price).ProductPrice();
    }
}

public class UpdateProductHandler(IRepository<ProductItem> repository, IRepository<Category> categories)
    : IRequestHandler<UpdateProductCommand, Result>
{
    public async Task<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id);
        if (product is null)
            return Result.Fail(ProductErrors.NotFound);

        // Quem já está em uma categoria inativada continua editável; só a troca exige categoria ativa.
        if (request.CategoryId != product.CategoryId
            && await categories.GetByIdAsync(request.CategoryId) is not { IsActive: true })
            return Result.Fail(ProductErrors.InvalidCategory);

        product.Update(request.Name, request.Description, request.Sku, request.Price, request.CategoryId);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(ProductErrors.DuplicateSku);
        }

        return Result.Ok();
    }
}

using System.Text.Json.Serialization;
using FluentResults;
using FluentValidation;
using MediatR;
using Product.Application.Common;
using Product.Domain.Categories;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;

namespace Product.Application.Categories.Commands;

public record UpdateCategoryCommand(string Name, string? Description) : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int Id { get; init; }
}

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(Category.NameMaxLength);
        RuleFor(c => c.Description).MaximumLength(Category.DescriptionMaxLength);
    }
}

public class UpdateCategoryHandler(IRepository<Category> repository, CacheInvalidator cache)
    : IRequestHandler<UpdateCategoryCommand, Result>
{
    public async Task<Result> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await repository.GetByIdAsync(request.Id);
        if (category is null)
            return Result.Fail(CategoryErrors.NotFound);

        category.Update(request.Name, request.Description);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(CategoryErrors.DuplicateName);
        }

        await cache.InvalidateAsync(CategoryResponse.CacheTag);

        return Result.Ok();
    }
}

using FluentResults;
using FluentValidation;
using MediatR;
using Product.Application.Common;
using Product.Domain.Categories;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;

namespace Product.Application.Categories.Commands;

public record CreateCategoryCommand(string Name, string? Description) : IGenericCommand<CategoryResponse>;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(Category.NameMaxLength);
        RuleFor(c => c.Description).MaximumLength(Category.DescriptionMaxLength);
    }
}

public class CreateCategoryHandler(IRepository<Category> repository, CacheInvalidator cache)
    : IRequestHandler<CreateCategoryCommand, Result<CategoryResponse>>
{
    public async Task<Result<CategoryResponse>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = new Category(request.Name, request.Description);
        await repository.AddAsync(category);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(CategoryErrors.DuplicateName);
        }

        await cache.InvalidateAsync(CategoryResponse.CacheTag);

        return CategoryResponse.From(category);
    }
}

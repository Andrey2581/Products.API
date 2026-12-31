using FluentResults;
using MediatR;
using Product.Application.Common;
using Product.Domain.Categories;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Repositories;

namespace Product.Application.Categories.Commands;

public record ChangeCategoryStatusCommand(int Id, bool IsActive) : IGenericCommand;

public class ChangeCategoryStatusHandler(IRepository<Category> repository, CacheInvalidator cache)
    : IRequestHandler<ChangeCategoryStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeCategoryStatusCommand request, CancellationToken cancellationToken)
    {
        var category = await repository.GetByIdAsync(request.Id);
        if (category is null)
            return Result.Fail(CategoryErrors.NotFound);

        category.ChangeStatus(request.IsActive);
        await repository.SaveChangesAsync(cancellationToken);

        await cache.InvalidateAsync(CategoryResponse.CacheTag);

        return Result.Ok();
    }
}

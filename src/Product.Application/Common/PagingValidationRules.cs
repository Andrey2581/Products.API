using FluentValidation;

namespace Product.Application.Common;

public static class PagingValidationRules
{
    // O teto evita estouro de int no cálculo do Skip.
    public static void ValidPage<T>(this IRuleBuilder<T, int> rule) => rule.InclusiveBetween(1, 1_000_000);

    public static void ValidPageSize<T>(this IRuleBuilder<T, int> rule) => rule.InclusiveBetween(1, 100);
}

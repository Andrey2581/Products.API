using FluentValidation;
using Product.Domain.Products;

namespace Product.Application.Products.Commands;

public static class ProductValidationRules
{
    public static void ProductName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(ProductItem.NameMaxLength);

    public static void ProductDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(ProductItem.DescriptionMaxLength);

    public static void ProductSku<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(ProductItem.SkuMaxLength);

    public static void ProductPrice<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).PrecisionScale(ProductItem.PricePrecision, ProductItem.PriceScale, ignoreTrailingZeros: true);
}

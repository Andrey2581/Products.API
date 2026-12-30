namespace Product.Api.Configurations.Security;

// Os códigos vêm do catálogo da Authentication.API e precisam ser iguais aos de lá.
public static class Permissions
{
    public const string CategoriesView = "categories.view";
    public const string CategoriesEdit = "categories.edit";
    public const string ProductsView = "products.view";
    public const string ProductsEdit = "products.edit";
    public const string StockView = "stock.view";
    public const string StockEdit = "stock.edit";

    public static readonly string[] All =
        [CategoriesView, CategoriesEdit, ProductsView, ProductsEdit, StockView, StockEdit];
}

using ServerApp.Models;

namespace ServerApp.Data;

/// <summary>
/// Simulated data store - replace with actual database context in production
/// </summary>
public static class ProductData
{
    public static readonly Product[] Products =
    [
        new(1, "Laptop", 1200.50, 25),
        new(2, "Headphones", 50.00, 100)
    ];

    public static readonly ProductWithCategory[] ProductsWithCategories =
    [
        new(1, "Laptop", 1200.50, 25, new Category(101, "Electronics")),
        new(2, "Headphones", 50.00, 100, new Category(102, "Accessories"))
    ];
}

namespace ServerApp.Models;

public record Product(int Id, string Name, double Price, int Stock);

public record Category(int Id, string Name);

public record ProductWithCategory(int Id, string Name, double Price, int Stock, Category Category);

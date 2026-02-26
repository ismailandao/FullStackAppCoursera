using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.OutputCaching;
using ServerApp.Services;
using ServerApp.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddCors();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(builder => builder.Expire(TimeSpan.FromMinutes(5)));
    options.AddPolicy("ProductsCache", builder => builder.Expire(TimeSpan.FromMinutes(10)).Tag("products"));
});

var app = builder.Build();

app.UseCors(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader());

app.UseOutputCache();

// Refactored endpoints using CacheService
app.MapGet("/api/products", (ICacheService cache) =>
{
    var products = cache.GetOrCreate("products_list", () => ProductData.Products);
    return Results.Ok(products);
}).CacheOutput("ProductsCache");

app.MapGet("/api/productlist", (ICacheService cache) =>
{
    var products = cache.GetOrCreate("productlist_detailed", () => ProductData.ProductsWithCategories);
    return Results.Ok(products);
}).CacheOutput("ProductsCache");

// Endpoint to invalidate cache
app.MapPost("/api/cache/invalidate", (ICacheService cache, IOutputCacheStore outputCache, CancellationToken ct) =>
{
    cache.RemoveByPrefix("product");
    outputCache.EvictByTagAsync("products", ct);
    return Results.Ok(new { Message = "Cache invalidated successfully" });
});

app.Run();

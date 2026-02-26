namespace ClientApp.Services;

/// <summary>
/// Generic client-side caching service to eliminate repetitive cache logic
/// </summary>
public interface IClientCacheService
{
    Task<CacheResult<T>> GetOrFetchAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T>> fetchFactory,
        bool forceRefresh = false,
        TimeSpan? cacheExpiration = null,
        TimeSpan? requestTimeout = null);
    
    void Invalidate(string cacheKey);
    void InvalidateAll();
}

public class ClientCacheService : IClientCacheService
{
    private readonly Dictionary<string, CacheEntry> _cache = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    
    private static readonly TimeSpan DefaultCacheExpiration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(30);

    public async Task<CacheResult<T>> GetOrFetchAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T>> fetchFactory,
        bool forceRefresh = false,
        TimeSpan? cacheExpiration = null,
        TimeSpan? requestTimeout = null)
    {
        var expiration = cacheExpiration ?? DefaultCacheExpiration;
        var timeout = requestTimeout ?? DefaultRequestTimeout;

        // Return cached data if valid and not forcing refresh
        if (!forceRefresh && TryGetFromCache<T>(cacheKey, expiration, out var cachedValue))
        {
            return new CacheResult<T> { Data = cachedValue, FromCache = true };
        }

        // Use semaphore to prevent multiple simultaneous requests for the same key
        await _semaphore.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (!forceRefresh && TryGetFromCache<T>(cacheKey, expiration, out cachedValue))
            {
                return new CacheResult<T> { Data = cachedValue, FromCache = true };
            }

            using var cts = new CancellationTokenSource(timeout);
            var data = await fetchFactory(cts.Token);
            
            _cache[cacheKey] = new CacheEntry(data!, DateTime.UtcNow);
            
            return new CacheResult<T> { Data = data, FromCache = false };
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Invalidate(string cacheKey)
    {
        _cache.Remove(cacheKey);
    }

    public void InvalidateAll()
    {
        _cache.Clear();
    }

    private bool TryGetFromCache<T>(string cacheKey, TimeSpan expiration, out T? value)
    {
        value = default;
        
        if (!_cache.TryGetValue(cacheKey, out var entry))
            return false;

        if (DateTime.UtcNow - entry.CreatedAt >= expiration)
        {
            _cache.Remove(cacheKey);
            return false;
        }

        value = (T)entry.Data;
        return true;
    }

    private record CacheEntry(object Data, DateTime CreatedAt);
}

public class CacheResult<T>
{
    public T? Data { get; set; }
    public bool FromCache { get; set; }
}

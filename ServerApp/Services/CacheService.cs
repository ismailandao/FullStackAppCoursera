using Microsoft.Extensions.Caching.Memory;

namespace ServerApp.Services;

/// <summary>
/// Generic caching service to eliminate repetitive cache logic
/// </summary>
public interface ICacheService
{
    T GetOrCreate<T>(string cacheKey, Func<T> factory, CacheOptions? options = null);
    void Remove(string cacheKey);
    void RemoveByPrefix(string prefix);
}

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly HashSet<string> _cacheKeys = new();
    private readonly object _lock = new();

    public CacheService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public T GetOrCreate<T>(string cacheKey, Func<T> factory, CacheOptions? options = null)
    {
        if (_cache.TryGetValue(cacheKey, out T? cachedValue) && cachedValue != null)
        {
            return cachedValue;
        }

        var value = factory();
        var cacheEntryOptions = CreateCacheEntryOptions(options ?? CacheOptions.Default);
        
        _cache.Set(cacheKey, value, cacheEntryOptions);
        
        lock (_lock)
        {
            _cacheKeys.Add(cacheKey);
        }

        return value;
    }

    public void Remove(string cacheKey)
    {
        _cache.Remove(cacheKey);
        lock (_lock)
        {
            _cacheKeys.Remove(cacheKey);
        }
    }

    public void RemoveByPrefix(string prefix)
    {
        List<string> keysToRemove;
        lock (_lock)
        {
            keysToRemove = _cacheKeys.Where(k => k.StartsWith(prefix)).ToList();
        }

        foreach (var key in keysToRemove)
        {
            Remove(key);
        }
    }

    private static MemoryCacheEntryOptions CreateCacheEntryOptions(CacheOptions options)
    {
        return new MemoryCacheEntryOptions()
            .SetSlidingExpiration(options.SlidingExpiration)
            .SetAbsoluteExpiration(options.AbsoluteExpiration)
            .SetPriority(options.Priority);
    }
}

public class CacheOptions
{
    public TimeSpan SlidingExpiration { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan AbsoluteExpiration { get; set; } = TimeSpan.FromMinutes(30);
    public CacheItemPriority Priority { get; set; } = CacheItemPriority.Normal;

    public static CacheOptions Default => new();
    
    public static CacheOptions ShortLived => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(1),
        AbsoluteExpiration = TimeSpan.FromMinutes(5)
    };

    public static CacheOptions LongLived => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(15),
        AbsoluteExpiration = TimeSpan.FromHours(1)
    };
}

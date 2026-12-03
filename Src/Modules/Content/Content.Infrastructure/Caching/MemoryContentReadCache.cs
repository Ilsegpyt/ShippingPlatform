using Content.Application.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace Content.Infrastructure.Caching;

// IMemoryCache-backed cache for public Content reads. All entries share one
// change token, so Invalidate() evicts every Content entry at once. The token
// is captured before loading, so a load that races with an invalidation is
// never kept as fresh data.
public sealed class MemoryContentReadCache(IMemoryCache cache)
    : IContentReadCache
{
    private const string KeyPrefix = "content:read:";
    private static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(10);

    private CancellationTokenSource _invalidation = new();

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken ct)
        where T : class
    {
        var cacheKey = KeyPrefix + key;

        if (cache.TryGetValue(cacheKey, out T? cached) && cached is not null)
            return cached;

        var invalidationToken = Volatile.Read(ref _invalidation).Token;

        var value = await factory(ct);

        if (!invalidationToken.IsCancellationRequested)
        {
            cache.Set(
                cacheKey,
                value,
                new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeToLive)
                    .AddExpirationToken(
                        new CancellationChangeToken(invalidationToken)));
        }

        return value;
    }

    public void Invalidate()
    {
        var previous = Interlocked.Exchange(
            ref _invalidation,
            new CancellationTokenSource());

        // Not disposed: in-flight loads may still hold its token.
        previous.Cancel();
    }
}

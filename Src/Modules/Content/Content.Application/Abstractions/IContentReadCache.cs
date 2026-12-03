namespace Content.Application.Abstractions;

// Process-local cache for public Content read models.
// Write handlers call Invalidate() after saving so admin edits appear immediately.
public interface IContentReadCache
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken ct)
        where T : class;

    void Invalidate();
}

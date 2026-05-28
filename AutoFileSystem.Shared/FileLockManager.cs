using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace AutoFileSystem.Shared.Concurrency
{
    public sealed class FileLockManager : IDisposable
    {
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks
            = new(StringComparer.OrdinalIgnoreCase);

        public async Task WaitAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var sem = _locks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync(cancellationToken);
        }

        public void Release(string filePath)
        {
            if (_locks.TryGetValue(filePath, out var sem))
            {
                try { sem.Release(); } catch (SemaphoreFullException) { }
            }
        }

        public void Dispose()
        {
            foreach (var kvp in _locks)
            {
                try { kvp.Value.Dispose(); } catch { }
            }
            _locks.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.ChangeDetection
{
    public interface IChangeDetector : IDisposable
    {
        void Start(
            IReadOnlyList<string> sourcePaths,
            Action<FileChangeEvent> onChange,
            Action<ChangeDetectorError> onError,
            CancellationToken cancellationToken);

        void Stop();
    }
}

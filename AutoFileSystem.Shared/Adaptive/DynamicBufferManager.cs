using System;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class DynamicBufferManager
    {
        private readonly BufferTierConfig _tierConfig;
        private readonly AdaptivePolicyConfig _policyConfig;
        private readonly IBackupLogger _logger;
        private double _baseMultiplier = 1.0;
        private readonly object _multiplierLock = new();

        public DynamicBufferManager(BufferTierConfig tierConfig, AdaptivePolicyConfig policyConfig, IBackupLogger? logger = null)
        {
            _tierConfig = tierConfig;
            _policyConfig = policyConfig;
            _logger = logger ?? new NullBackupLogger();
        }

        public int GetBufferSize(long fileSize)
        {
            try
            {
                double multiplier;
                lock (_multiplierLock)
                {
                    multiplier = _baseMultiplier;
                }

                int baseSize;
                if (fileSize < _tierConfig.SmallFileThresholdBytes)
                    baseSize = _tierConfig.SmallFileBufferBytes;
                else if (fileSize < _tierConfig.LargeFileThresholdBytes)
                    baseSize = _tierConfig.MediumFileBufferBytes;
                else
                    baseSize = _tierConfig.LargeFileBufferBytes;

                var adjusted = (int)(baseSize * multiplier);
                return Math.Clamp(adjusted, _policyConfig.Bounds.MinBufferBytes, _policyConfig.Bounds.MaxBufferBytes);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[DynamicBufferManager] GetBufferSize error: {ex.Message}");
                return _tierConfig.MediumFileBufferBytes;
            }
        }

        public void AdjustBaseMultiplier(double multiplier)
        {
            try
            {
                var clamped = Math.Clamp(multiplier, 0.25, 4.0);
                lock (_multiplierLock)
                {
                    _baseMultiplier = clamped;
                }
                _logger.Log(BackupLogLevel.Info, $"[DynamicBufferManager] BaseMultiplier→{clamped:F2}");
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[DynamicBufferManager] AdjustBaseMultiplier error: {ex.Message}");
            }
        }

        public int CurrentBufferSize
        {
            get
            {
                lock (_multiplierLock)
                {
                    return (int)(_tierConfig.MediumFileBufferBytes * _baseMultiplier);
                }
            }
        }
    }
}

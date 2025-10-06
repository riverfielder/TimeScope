using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Indexing.Vss
{
    public sealed class VssSnapshotProvider : IVssSnapshotProvider
    {
        private VssInterop.IVssBackupComponents? backupComponents;
        private Guid snapshotSetId;
        private Guid snapshotId;
        private string? snapshotDevicePath;

        public async ValueTask DisposeAsync()
        {
            if (backupComponents != null)
            {
                Marshal.ReleaseComObject(backupComponents);
                backupComponents = null;
            }
        }

        public async Task<(bool ok, string? snapshotRoot)> CreateSnapshotAsync(string volumeRoot, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(volumeRoot))
                throw new ArgumentException("volumeRoot is null or empty", nameof(volumeRoot));

            try
            {
                var volume = GetVolumePathName(volumeRoot);
                if (string.IsNullOrEmpty(volume))
                    return (false, null);

                // 初始化 VSS 组件
                int hr = VssInterop.CreateVssBackupComponents(out backupComponents);
                if (hr != 0 || backupComponents == null)
                    return (false, null);

                backupComponents.InitializeForBackup(null);
                backupComponents.SetBackupState(false, false, 1 /* VSS_BT_FULL */, false);
                backupComponents.StartSnapshotSet(out snapshotSetId);

                // 添加卷到快照集
                backupComponents.AddToSnapshotSet(volume, Guid.Empty, out snapshotId);

                // 准备快照
                backupComponents.PrepareForBackup(out IntPtr prepareAsync);
                await WaitForAsync(prepareAsync, ct);

                // 执行快照
                backupComponents.DoSnapshotSet(out IntPtr doAsync);
                await WaitForAsync(doAsync, ct);

                // 获取快照属性
                backupComponents.GetSnapshotProperties(snapshotId, out var prop);
                snapshotDevicePath = prop.m_pwszSnapshotDeviceObject;

                if (string.IsNullOrEmpty(snapshotDevicePath))
                    return (false, null);

                // 将快照设备路径转换为可访问路径
                var accessiblePath = $@"\\?\GLOBALROOT\Device\{Path.GetFileName(snapshotDevicePath)}\";
                return (true, accessiblePath);
            }
            catch (COMException ex)
            {
                return (false, ClassifyVssError(ex));
            }
            catch (Exception)
            {
                return (false, null);
            }
        }

        private static async Task WaitForAsync(IntPtr asyncPtr, CancellationToken ct)
        {
            if (asyncPtr == IntPtr.Zero) return;

            var async = (VssInterop.IVssAsync)Marshal.GetObjectForIUnknown(asyncPtr);
            try
            {
                await Task.Run(() =>
                {
                    const uint INFINITE = unchecked((uint)-1);
                    async.Wait(INFINITE);
                    async.QueryStatus(out int hrResult, out _);
                    if (hrResult != 0)
                        throw new COMException("VSS async operation failed", hrResult);
                }, ct);
            }
            finally
            {
                Marshal.ReleaseComObject(async);
                Marshal.Release(asyncPtr);
            }
        }

        private static string? GetVolumePathName(string path)
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root)) return null;
            
            // 确保卷路径格式正确（如 C:\）
            if (!root.EndsWith(@"\")) root += @"\";
            return root;
        }

        private static string ClassifyVssError(COMException ex)
        {
            return ex.HResult switch
            {
                unchecked((int)0x80042302) => "vss_bad_state: VSS service not ready",
                unchecked((int)0x80042316) => "vss_volume_not_supported: Volume does not support VSS",
                unchecked((int)0x8004230C) => "vss_insufficient_storage: Insufficient storage for shadow copy",
                unchecked((int)0x80042308) => "vss_provider_not_registered: No VSS provider registered",
                unchecked((int)0x80070005) => "access_denied: Requires administrator privileges",
                _ => $"vss_error_{ex.HResult:X8}: {ex.Message}"
            };
        }
    }
}


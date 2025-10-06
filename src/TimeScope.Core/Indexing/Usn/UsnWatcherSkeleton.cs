using System;
using System.Buffers;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Indexing.Usn
{
    // 占位：后续以 P/Invoke DeviceIoControl 访问 USN Journal
    public sealed class UsnWatcherSkeleton : IUsnWatcher
    {
        public event Action<DateTime>? Activity;
        public event Action<UsnParsedRecord>? RecordReceived;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public Task StartAsync(string volumeRoot, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(volumeRoot))
                throw new ArgumentException("volumeRoot is null or empty", nameof(volumeRoot));

            return Task.Run(() =>
            {
                using var h = UsnNative.OpenVolume(volumeRoot);
                // 查询当前 Journal 信息
                if (!UsnNative.DeviceIoControl(h, UsnNative.FSCTL_QUERY_USN_JOURNAL, IntPtr.Zero, 0, out UsnNative.USN_JOURNAL_DATA_V2 data, Marshal.SizeOf<UsnNative.USN_JOURNAL_DATA_V2>(), out _, IntPtr.Zero))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "FSCTL_QUERY_USN_JOURNAL failed");

                long nextUsn = data.NextUsn;
                byte[] buffer = ArrayPool<byte>.Shared.Rent(1024 * 1024);
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        var readReq = new UsnNative.READ_USN_JOURNAL_DATA_V1
                        {
                            StartUsn = nextUsn,
                            ReasonMask = 0xFFFFFFFF,
                            ReturnOnlyOnClose = 0,
                            Timeout = 0,
                            BytesToWaitFor = 0,
                            UsnJournalID = data.UsnJournalID
                        };

                        if (!UsnNative.DeviceIoControl(h, UsnNative.FSCTL_READ_USN_JOURNAL, ref readReq, Marshal.SizeOf<UsnNative.READ_USN_JOURNAL_DATA_V1>(), buffer, buffer.Length, out int bytes, IntPtr.Zero))
                        {
                            int err = Marshal.GetLastWin32Error();
                            throw new System.ComponentModel.Win32Exception(err, "FSCTL_READ_USN_JOURNAL failed");
                        }
                        if (bytes <= sizeof(long))
                        {
                            Thread.Sleep(200); // 无变更
                            continue;
                        }

                        // 第一个 8 字节是下一次起始 USN
                        nextUsn = BitConverter.ToInt64(buffer, 0);
                        foreach (var rec in UsnRecordParser.ParseBuffer(buffer, bytes))
                        {
                            // 触发记录接收事件
                            RecordReceived?.Invoke(rec);
                        }
                        Activity?.Invoke(DateTime.UtcNow);
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }
            }, ct);
        }
    }
}



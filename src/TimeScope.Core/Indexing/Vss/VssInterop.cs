using System;
using System.Runtime.InteropServices;

namespace TimeScope.Core.Indexing.Vss
{
    // VSS COM 接口基础定义（简化版，用于创建快照）
    internal static class VssInterop
    {
        public static readonly Guid CLSID_VssCoordinator = new Guid("E579AB5F-1CC4-44b4-BED9-DE0991FF0623");
        
        [ComImport, Guid("AE1C7110-2F60-11d3-8A39-00C04F72D8E3")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IVssBackupComponents
        {
            void InitializeForBackup([MarshalAs(UnmanagedType.BStr)] string? bstrXML);
            void SetBackupState([MarshalAs(UnmanagedType.Bool)] bool bSelectComponents,
                [MarshalAs(UnmanagedType.Bool)] bool bBackupBootableSystemState,
                int backupType, [MarshalAs(UnmanagedType.Bool)] bool bPartialFileSupport);
            void StartSnapshotSet(out Guid pSnapshotSetId);
            void AddToSnapshotSet([MarshalAs(UnmanagedType.LPWStr)] string pwszVolumeName,
                Guid ProviderId, out Guid pSnapshotId);
            void PrepareForBackup(out IntPtr ppAsync);
            void DoSnapshotSet(out IntPtr ppAsync);
            void GetSnapshotProperties(Guid snapshotId, out VSS_SNAPSHOT_PROP pProp);
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct VSS_SNAPSHOT_PROP
        {
            public Guid m_SnapshotId;
            public Guid m_SnapshotSetId;
            public int m_lSnapshotsCount;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszSnapshotDeviceObject;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszOriginalVolumeName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszOriginatingMachine;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszServiceMachine;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszExposedName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string m_pwszExposedPath;
            public Guid m_ProviderId;
            public int m_lSnapshotAttributes;
            public long m_tsCreationTimestamp;
            public int m_eStatus;
        }

        [ComImport, Guid("507C37B4-CF5B-4e95-B0AF-14EB9767467E")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IVssAsync
        {
            void Cancel();
            void Wait(uint dwMilliseconds);
            void QueryStatus(out int pHrResult, out int pReserved);
        }

        [DllImport("VssApi.dll", CharSet = CharSet.Unicode)]
        internal static extern int CreateVssBackupComponents(out IVssBackupComponents ppBackup);
    }
}


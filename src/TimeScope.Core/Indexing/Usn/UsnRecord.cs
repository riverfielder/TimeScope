using System;
using System.Runtime.InteropServices;

namespace TimeScope.Core.Indexing.Usn
{
    [Flags]
    public enum UsnReason : uint
    {
        DataOverwrite = 0x00000001,
        DataExtend = 0x00000002,
        DataTruncation = 0x00000004,
        NamedDataOverwrite = 0x00000010,
        NamedDataExtend = 0x00000020,
        NamedDataTruncation = 0x00000040,
        FileCreate = 0x00000100,
        FileDelete = 0x00000200,
        EaChange = 0x00000400,
        SecurityChange = 0x00000800,
        RenameOldName = 0x00001000,
        RenameNewName = 0x00002000,
        IndexableChange = 0x00004000,
        BasicInfoChange = 0x00008000,
        HardLinkChange = 0x00010000,
        CompressionChange = 0x00020000,
        EncryptionChange = 0x00040000,
        ObjectIdChange = 0x00080000,
        ReparsePointChange = 0x00100000,
        StreamChange = 0x00200000,
        TransactedChange = 0x00400000,
        IntegrityChange = 0x00800000,
        Close = 0x80000000
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct USN_RECORD_V2
    {
        public uint RecordLength;
        public ushort MajorVersion;
        public ushort MinorVersion;
        public ulong FileReferenceNumber;
        public ulong ParentFileReferenceNumber;
        public long Usn;
        public long TimeStamp; // FILETIME
        public UsnReason Reason;
        public uint SourceInfo;
        public uint SecurityId;
        public uint FileAttributes;
        public ushort FileNameLength;
        public ushort FileNameOffset;
        // WCHAR FileName[FileNameLength/2];
    }

    public sealed class UsnParsedRecord
    {
        public ulong FileReferenceNumber { get; init; }
        public ulong ParentFileReferenceNumber { get; init; }
        public long Usn { get; init; }
        public DateTime TimestampUtc { get; init; }
        public UsnReason Reason { get; init; }
        public uint FileAttributes { get; init; }
        public string FileName { get; init; } = string.Empty;
    }

    internal static class UsnRecordParser
    {
        public static IEnumerable<UsnParsedRecord> ParseBuffer(byte[] buffer, int bytes)
        {
            // first 8 bytes: nextUsn pointer
            int offset = sizeof(long);
            while (offset + Marshal.SizeOf<USN_RECORD_V2>() <= bytes)
            {
                var rec = MemoryMarshal.Read<USN_RECORD_V2>(new ReadOnlySpan<byte>(buffer, offset, Marshal.SizeOf<USN_RECORD_V2>()));
                if (rec.RecordLength == 0 || offset + rec.RecordLength > bytes) break;
                var nameBytes = new ReadOnlySpan<byte>(buffer, offset + rec.FileNameOffset, rec.FileNameLength);
                string fileName = System.Text.Encoding.Unicode.GetString(nameBytes);
                yield return new UsnParsedRecord
                {
                    FileReferenceNumber = rec.FileReferenceNumber,
                    ParentFileReferenceNumber = rec.ParentFileReferenceNumber,
                    Usn = rec.Usn,
                    TimestampUtc = DateTime.FromFileTimeUtc(rec.TimeStamp),
                    Reason = rec.Reason,
                    FileAttributes = rec.FileAttributes,
                    FileName = fileName
                };
                offset += (int)rec.RecordLength;
            }
        }
    }
}



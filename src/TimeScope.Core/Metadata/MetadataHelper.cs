using System;
using System.IO;
using System.Security.AccessControl;
using System.Text.Json;

namespace TimeScope.Core.Metadata
{
    public sealed class FileMetadata
    {
        public string? AclSddl { get; set; }
        public Dictionary<string, long>? AlternateDataStreams { get; set; }
    }

    public static class MetadataHelper
    {
        public static FileMetadata CaptureMetadata(string filePath)
        {
            var metadata = new FileMetadata();
            
            try
            {
                var fi = new FileInfo(filePath);
                var acl = fi.GetAccessControl();
                metadata.AclSddl = acl.GetSecurityDescriptorSddlForm(AccessControlSections.All);
            }
            catch { }

            // ADS 捕获占位（需 P/Invoke FindFirstStreamW）
            metadata.AlternateDataStreams = new Dictionary<string, long>();
            
            return metadata;
        }

        public static void RestoreMetadata(string filePath, FileMetadata metadata)
        {
            try
            {
                if (!string.IsNullOrEmpty(metadata.AclSddl))
                {
                    var fi = new FileInfo(filePath);
                    var acl = new FileSecurity();
                    acl.SetSecurityDescriptorSddlForm(metadata.AclSddl);
                    fi.SetAccessControl(acl);
                }
            }
            catch { }
        }

        public static string SerializeMetadata(FileMetadata metadata)
        {
            return JsonSerializer.Serialize(metadata);
        }

        public static FileMetadata? DeserializeMetadata(string json)
        {
            return JsonSerializer.Deserialize<FileMetadata>(json);
        }
    }
}


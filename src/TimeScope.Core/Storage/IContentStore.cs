using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Storage
{
    public interface IContentStore
    {
        // 计算并存储文件内容（若已存在则复用），返回 contentId 与存储路径
        Task<(long contentId, string storagePath, string sha256, long size)> PutAsync(Stream content, CancellationToken ct);

        // 通过 sha256 查询已存在内容
        Task<(long contentId, string storagePath, long size)?> TryGetByHashAsync(string sha256, CancellationToken ct);

        // 读取内容到目标流
        Task CopyToAsync(long contentId, Stream destination, CancellationToken ct);
    }
}



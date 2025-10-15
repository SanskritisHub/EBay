using System.Threading.Tasks;

namespace GComm.Core.Utils
{
    public interface ICloudStorageUtil
    {
        Task<byte[]> DownloadFileFromBlobStorage(string fileName);
        Task<bool> DeleteFileFromBlobStorage(string fileName);
    }
}
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using System;
using System.IO;
using System.Threading.Tasks;

namespace GComm.Core.Utils
{
    public class AzureStorageUtil : ICloudStorageUtil
    {
        private readonly string StorageConnectionString;
        private readonly CloudBlobClient CloudBlobClient;
        public AzureStorageUtil(string storageConnectionString)
        {
            StorageConnectionString = storageConnectionString;
            var cloudStorageAccount = CloudStorageAccount.Parse(StorageConnectionString);
            CloudBlobClient = cloudStorageAccount.CreateCloudBlobClient();
        }

        public async Task<bool> DeleteFileFromBlobStorage(string fileName)
        {
            ICloudBlob blob = await GetBlobReference(fileName);
            if (blob != null)
            {
                return await blob.DeleteIfExistsAsync();
            }
            return false;
        }

        private async Task<ICloudBlob> GetBlobReference(string fileName)
        {
            return await CloudBlobClient.GetBlobReferenceFromServerAsync(new Uri(fileName));
        }

        public async Task<byte[]> DownloadFileFromBlobStorage(string fileName)
        {
            var blob = await GetBlobReference(fileName);
            using var memoryStream = new MemoryStream();
            await blob.DownloadToStreamAsync(memoryStream).ConfigureAwait(false);
            return memoryStream.ToArray();
        }
    }
}

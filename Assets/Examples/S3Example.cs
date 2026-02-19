using UnityEngine;
using UnityEngine.UI;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.Runtime;
using System.IO;
using System;
using System.Collections.Generic;
using Amazon.CognitoIdentity;
using Amazon;
using System.Threading.Tasks;

namespace AWSSDK.Examples
{
    public class S3Example : MonoBehaviour
    {
        [Header("AWS Configuration")]
        public string IdentityPoolId = "";
        public string CognitoIdentityRegion = RegionEndpoint.USEast1.SystemName;
        public string S3Region = RegionEndpoint.USEast1.SystemName;
        public string S3BucketName = null;
        public string SampleFileName = "testfile.txt";

        [Header("UI References")]
        public Button GetBucketListButton = null;
        public Button PostBucketButton = null;
        public Button GetObjectsListButton = null;
        public Button DeleteObjectButton = null;
        public Button GetObjectButton = null;
        public Text ResultText = null;

        private IAmazonS3 _s3Client;
        private AWSCredentials _credentials;

        private RegionEndpoint _CognitoIdentityRegion => RegionEndpoint.GetBySystemName(CognitoIdentityRegion);
        private RegionEndpoint _S3Region => RegionEndpoint.GetBySystemName(S3Region);

        private AWSCredentials Credentials
        {
            get
            {
                if (_credentials == null)
                    _credentials = new CognitoAWSCredentials(IdentityPoolId, _CognitoIdentityRegion);
                return _credentials;
            }
        }

        private IAmazonS3 Client
        {
            get
            {
                if (_s3Client == null)
                    _s3Client = new AmazonS3Client(Credentials, _S3Region);
                return _s3Client;
            }
        }

        void Start()
        {
            // UnityInitializer.AttachToGameObject is DELETED. No longer needed with .NET Standard DLLs.
            
            GetBucketListButton.onClick.AddListener(async () => await GetBucketList());
            PostBucketButton.onClick.AddListener(async () => await PostObject());
            GetObjectsListButton.onClick.AddListener(async () => await GetObjects());
            DeleteObjectButton.onClick.AddListener(async () => await DeleteObject());
            GetObjectButton.onClick.AddListener(async () => await GetObject());
        }

        #region Get Bucket List
        public async Task GetBucketList()
        {
            ResultText.text = "Fetching all the Buckets...";
            try
            {
                var response = await Client.ListBucketsAsync();
                ResultText.text = "Got Response \nPrinting now: \n";
                foreach (var s3b in response.Buckets)
                {
                    ResultText.text += $"bucket = {s3b.BucketName}, created = {s3b.CreationDate}\n";
                }
            }
            catch (Exception e)
            {
                ResultText.text = $"Got Exception: {e.Message}";
                Debug.LogException(e);
            }
        }
        #endregion

        private async Task GetObject()
        {
            ResultText.text = $"Fetching {SampleFileName} from {S3BucketName}...";
            try
            {
                var response = await Client.GetObjectAsync(S3BucketName, SampleFileName);
                using (StreamReader reader = new StreamReader(response.ResponseStream))
                {
                    string data = await reader.ReadToEndAsync();
                    ResultText.text = $"Data from S3:\n{data}";
                }
            }
            catch (Exception e)
            {
                ResultText.text = $"Error fetching object: {e.Message}";
            }
        }

        public async Task PostObject()
        {
            ResultText.text = "Preparing file...";
            string fileName = GetFileHelper();
            string filePath = Path.Combine(Application.persistentDataPath, fileName);

            try
            {
                // PutObjectRequest is more modern and reliable than PostObjectRequest in .NET Standard
                var request = new PutObjectRequest()
                {
                    BucketName = S3BucketName,
                    Key = fileName,
                    FilePath = filePath,
                    CannedACL = S3CannedACL.Private
                };

                ResultText.text = "Uploading to S3...";
                var response = await Client.PutObjectAsync(request);
                
                ResultText.text = $"Successfully posted {fileName} to {S3BucketName}. Status: {response.HttpStatusCode}";
            }
            catch (Exception e)
            {
                ResultText.text = $"Exception during upload: {e.Message}";
            }
        }

        public async Task GetObjects()
        {
            ResultText.text = $"Fetching objects from {S3BucketName}...";
            try
            {
                var request = new ListObjectsV2Request { BucketName = S3BucketName };
                var response = await Client.ListObjectsV2Async(request);

                ResultText.text = "Objects found:\n";
                foreach (var obj in response.S3Objects)
                {
                    ResultText.text += $"{obj.Key} ({obj.Size} bytes)\n";
                }
            }
            catch (Exception e)
            {
                ResultText.text = $"Error listing objects: {e.Message}";
            }
        }

        public async Task DeleteObject()
        {
            ResultText.text = $"Deleting {SampleFileName} from {S3BucketName}...";
            try
            {
                var request = new DeleteObjectRequest
                {
                    BucketName = S3BucketName,
                    Key = SampleFileName
                };

                await Client.DeleteObjectAsync(request);
                ResultText.text = $"Deleted {SampleFileName} successfully.";
            }
            catch (Exception e)
            {
                ResultText.text = $"Error deleting object: {e.Message}";
            }
        }
        
        public async Task UploadScreenshot(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                ResultText.text = "Error: Screenshot file not found.";
                return;
            }

            string fileName = Path.GetFileName(filePath); // Keeps the name generated by XREAL
    
            try
            {
                var request = new PutObjectRequest()
                {
                    BucketName = S3BucketName,
                    Key = fileName,
                    FilePath = filePath,
                    CannedACL = S3CannedACL.Private
                };

                ResultText.text = $"Uploading {fileName} to S3...";
                var response = await Client.PutObjectAsync(request);
        
                ResultText.text = $"Successfully uploaded to S3! Code: {response.HttpStatusCode}";
        
                // Optional: Delete local file after upload to save space on Beam Pro
                // File.Delete(filePath); 
            }
            catch (Exception e)
            {
                ResultText.text = $"S3 Upload Failed: {e.Message}";
                Debug.LogError(e);
            }
        }

        #region Helpers
        private string GetFileHelper()
        {
            var fileName = SampleFileName;
            string path = Path.Combine(Application.persistentDataPath, fileName);

            if (!File.Exists(path))
            {
                File.WriteAllText(path, "This is a sample s3 file uploaded from modern Unity .NET Standard SDK");
            }
            return fileName;
        }
        #endregion
    }
}
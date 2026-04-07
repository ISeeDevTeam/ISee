# S3Uploader.cs

- [<- Back to API Reference](../index.md)
- [<- Back to Scripts](index.md)

<a id="class-s3uploader"></a>
## Type: `S3Uploader` (class)

| Member | Description |
|---|---|
| <a id="member-s3uploader-updatestatus"></a>`void UpdateStatus(string msg)` | Writes upload status to UI text and Unity log output. |
| <a id="member-s3uploader-uploadscreenshot"></a>`void UploadScreenshot(string filePath)` | Validates file existence and starts credential-and-upload coroutine chain. |
| <a id="member-s3uploader-fetchcredentialsandupload"></a>`IEnumerator FetchCredentialsAndUpload(string filePath)` | Calls Cognito `GetId`, exchanges for temporary credentials, then delegates to S3 upload routine. |
| <a id="member-s3uploader-uploadtos3routine"></a>`IEnumerator UploadToS3Routine(string filePath, string accKey, string secKey, string sessToken)` | Builds canonical SigV4 request, signs PUT headers, uploads image, and reports success/failure status. |
| <a id="member-s3uploader-createcognitorequest"></a>`UnityWebRequest CreateCognitoRequest(string url, string target, string json)` | Creates Cognito POST request with AWS JSON protocol headers and payload body. |
| <a id="member-s3uploader-getsignaturekey"></a>`byte[] GetSignatureKey(string key, string dateStamp, string regionName, string serviceName)` | Derives chained HMAC signing key for date/region/service/aws4_request scope. |
| <a id="member-s3uploader-hashsha256"></a>`string HashSHA256(byte[] data)` | Hashes bytes with SHA-256 and encodes lowercase hex digest. |
| <a id="member-s3uploader-hmacsha256"></a>`byte[] HmacSHA256(byte[] key, string data)` | Computes HMAC-SHA256 signature bytes for UTF-8 input text. |
| <a id="member-s3uploader-tohexstring"></a>`string ToHexString(byte[] data)` | Converts raw bytes to contiguous lowercase hexadecimal representation. |

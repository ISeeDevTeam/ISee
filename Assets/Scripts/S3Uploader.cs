using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.IO;
using System;
using System.Text;
using System.Security.Cryptography;
using UnityEngine.UI;

public class S3Uploader : MonoBehaviour
{
    [Header("Cognito Settings")]
    public string identityPoolId = "us-east-1:xxxx-xxxx-xxxx"; 
    public string region = "us-east-1";
    public string bucketName = "your-bucket-name";
    
    [Header("UI Feedback")]
    public Text statusText; // Assign your UI Text here

    /// <summary>
    /// Updates user-facing status text and mirrors the message to the Unity console.
    /// </summary>
    /// <param name="msg">Status message to display.</param>
    private void UpdateStatus(string msg)
    {
        /* <summary>Snippet: mirror status updates to both UI text and Unity console logs.</summary> */
        if (statusText != null) statusText.text = $"[S3]: {msg}";
        Debug.Log(msg);
    }

    /// <summary>
    /// Starts screenshot upload flow when the file exists on disk.
    /// </summary>
    /// <param name="filePath">Absolute path to the screenshot file.</param>
    public void UploadScreenshot(string filePath)
    {
        /* <summary>Snippet: validate screenshot path before launching upload coroutine chain.</summary> */
        if (!File.Exists(filePath)) return;
        StartCoroutine(FetchCredentialsAndUpload(filePath));
    }

    /// <summary>
    /// Requests temporary Cognito credentials and then uploads the screenshot to S3.
    /// </summary>
    /// <param name="filePath">Absolute path to the screenshot file.</param>
    /// <returns>Coroutine enumerator used by Unity.</returns>
    IEnumerator FetchCredentialsAndUpload(string filePath)
    {
        string idUrl = $"https://cognito-identity.{region}.amazonaws.com/";
        
        /* <summary>Snippet: request Cognito identity ID for the configured identity pool.</summary> */
        // 1. Get Identity ID
        string idPayload = "{\"IdentityPoolId\":\"" + identityPoolId + "\"}";
        using (UnityWebRequest idReq = CreateCognitoRequest(idUrl, "AWSCognitoIdentityService.GetId", idPayload))
        {
            yield return idReq.SendWebRequest();
            if (idReq.result != UnityWebRequest.Result.Success) yield break;
            var idData = JsonUtility.FromJson<CognitoIdResponse>(idReq.downloadHandler.text);

            /* <summary>Snippet: exchange identity ID for temporary AWS credentials.</summary> */
            // 2. Get Temporary Credentials
            string credsPayload = "{\"IdentityId\":\"" + idData.IdentityId + "\"}";
            using (UnityWebRequest credReq = CreateCognitoRequest(idUrl, "AWSCognitoIdentityService.GetCredentialsForIdentity", credsPayload))
            {
                yield return credReq.SendWebRequest();
                if (credReq.result != UnityWebRequest.Result.Success) yield break;
                var creds = JsonUtility.FromJson<CredsResponse>(credReq.downloadHandler.text);
                
                /* <summary>Snippet: hand temporary credentials to SigV4 upload coroutine.</summary> */
                // 3. Upload to S3 using temporary keys
                yield return StartCoroutine(UploadToS3Routine(
                    filePath, 
                    creds.Credentials.AccessKeyId, 
                    creds.Credentials.SecretKey, 
                    creds.Credentials.SessionToken
                ));
            }
        }
    }

    /// <summary>
    /// Performs an AWS Signature Version 4 signed PUT upload to S3.
    /// </summary>
    /// <param name="filePath">Absolute path to the screenshot file.</param>
    /// <param name="accKey">Temporary AWS access key ID.</param>
    /// <param name="secKey">Temporary AWS secret access key.</param>
    /// <param name="sessToken">Temporary AWS session token.</param>
    /// <returns>Coroutine enumerator used by Unity.</returns>
    IEnumerator UploadToS3Routine(string filePath, string accKey, string secKey, string sessToken)
    {
        /* <summary>Snippet: assemble upload payload, endpoint metadata, and AWS timestamp strings.</summary> */
        byte[] data = File.ReadAllBytes(filePath);
        string fileName = Path.GetFileName(filePath);
        string host = $"{bucketName}.s3.{region}.amazonaws.com";
        string endpoint = $"https://{host}/{fileName}";

        DateTime now = DateTime.UtcNow;
        string amzDate = now.ToString("yyyyMMddTHHmmssZ");
        string dateStamp = now.ToString("yyyyMMdd");

        /* <summary>Snippet: build canonical request and derive SigV4 signing material.</summary> */
        // SigV4 Specifics
        string payloadHash = HashSHA256(data);
        string canonicalHeaders = $"host:{host}\nx-amz-content-sha256:{payloadHash}\nx-amz-date:{amzDate}\nx-amz-security-token:{sessToken}\n";
        string signedHeaders = "host;x-amz-content-sha256;x-amz-date;x-amz-security-token";
        
        string canonicalRequest = $"PUT\n/{fileName}\n\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";
        
        string credentialScope = $"{dateStamp}/{region}/s3/aws4_request";
        string stringToSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{credentialScope}\n{HashSHA256(Encoding.UTF8.GetBytes(canonicalRequest))}";

        byte[] signingKey = GetSignatureKey(secKey, dateStamp, region, "s3");
        string signature = ToHexString(HmacSHA256(signingKey, stringToSign));

        /* <summary>Snippet: issue signed PUT request and report final upload result.</summary> */
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "PUT"))
        {
            request.uploadHandler = new UploadHandlerRaw(data);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("x-amz-date", amzDate);
            request.SetRequestHeader("x-amz-security-token", sessToken);
            request.SetRequestHeader("x-amz-content-sha256", payloadHash);
            request.SetRequestHeader("Authorization", $"AWS4-HMAC-SHA256 Credential={accKey}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signature}");
            request.SetRequestHeader("Content-Type", "image/jpeg");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) Debug.Log("S3 Upload Success via Cognito!");
            else Debug.LogError($"S3 Error: {request.downloadHandler.text}");
            
            if (request.result == UnityWebRequest.Result.Success) 
                UpdateStatus("SUCCESS: Screenshot uploaded to S3!");
            else 
                UpdateStatus($"UPLOAD FAILED: {request.error}");
        }
    }

    #region Helpers
    /// <summary>
    /// Creates a Cognito API request with the required headers and JSON payload.
    /// </summary>
    /// <param name="url">Cognito service endpoint URL.</param>
    /// <param name="target">AWS target operation header value.</param>
    /// <param name="json">JSON payload body.</param>
    /// <returns>Configured UnityWebRequest ready to send.</returns>
    private UnityWebRequest CreateCognitoRequest(string url, string target, string json)
    {
        /* <summary>Snippet: create POST request with AWS JSON protocol headers and payload.</summary> */
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/x-amz-json-1.1");
        request.SetRequestHeader("X-Amz-Target", target);
        return request;
    }

    /// <summary>
    /// Derives the SigV4 signing key for a specific date, region, and service.
    /// </summary>
    /// <param name="key">AWS secret access key.</param>
    /// <param name="dateStamp">Request date in yyyyMMdd format.</param>
    /// <param name="regionName">AWS region name.</param>
    /// <param name="serviceName">AWS service name, for example s3.</param>
    /// <returns>Derived signing key bytes for AWS4 request signing.</returns>
    byte[] GetSignatureKey(string key, string dateStamp, string regionName, string serviceName)
    {
        /* <summary>Snippet: derive chained HMAC signing key for date, region, service, and aws4_request scope.</summary> */
        byte[] kSecret = Encoding.UTF8.GetBytes("AWS4" + key);
        byte[] kDate = HmacSHA256(kSecret, dateStamp);
        byte[] kRegion = HmacSHA256(kDate, regionName);
        byte[] kService = HmacSHA256(kRegion, serviceName);
        return HmacSHA256(kService, "aws4_request");
    }

    /// <summary>
    /// Computes a SHA-256 hash and returns lowercase hex.
    /// </summary>
    /// <param name="data">Binary content to hash.</param>
    /// <returns>SHA-256 digest as lowercase hexadecimal.</returns>
    string HashSHA256(byte[] data)
    {
        /* <summary>Snippet: compute SHA-256 digest bytes and encode them as lowercase hexadecimal.</summary> */
        using (SHA256 h = SHA256.Create()) return ToHexString(h.ComputeHash(data));
    }

    /// <summary>
    /// Computes HMAC-SHA256 bytes for the provided text using a binary key.
    /// </summary>
    /// <param name="key">HMAC key bytes.</param>
    /// <param name="data">UTF-8 text payload to sign.</param>
    /// <returns>Computed HMAC digest bytes.</returns>
    byte[] HmacSHA256(byte[] key, string data)
    {
        /* <summary>Snippet: sign UTF-8 data with HMAC-SHA256 using the provided binary key.</summary> */
        using (HMACSHA256 h = new HMACSHA256(key)) return h.ComputeHash(Encoding.UTF8.GetBytes(data));
    }

    /// <summary>
    /// Converts binary data to lowercase hexadecimal text.
    /// </summary>
    /// <param name="data">Input bytes to convert.</param>
    /// <returns>Lowercase hexadecimal string representation.</returns>
    string ToHexString(byte[] data)
    {
        /* <summary>Snippet: flatten byte array to lowercase hex without separators.</summary> */
        return BitConverter.ToString(data).Replace("-", "").ToLower();
    }
    #endregion
}

[Serializable] public class CognitoIdResponse { public string IdentityId; }
[Serializable] public class CredsResponse { public CredsDetails Credentials; }
[Serializable] public class CredsDetails { public string AccessKeyId; public string SecretKey; public string SessionToken; }
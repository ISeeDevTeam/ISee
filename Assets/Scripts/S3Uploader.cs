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

    private void UpdateStatus(string msg)
    {
        if (statusText != null) statusText.text = $"[S3]: {msg}";
        Debug.Log(msg);
    }

    public void UploadScreenshot(string filePath)
    {
        if (!File.Exists(filePath)) return;
        StartCoroutine(FetchCredentialsAndUpload(filePath));
    }

    IEnumerator FetchCredentialsAndUpload(string filePath)
    {
        string idUrl = $"https://cognito-identity.{region}.amazonaws.com/";
        
        // 1. Get Identity ID
        string idPayload = "{\"IdentityPoolId\":\"" + identityPoolId + "\"}";
        using (UnityWebRequest idReq = CreateCognitoRequest(idUrl, "AWSCognitoIdentityService.GetId", idPayload))
        {
            yield return idReq.SendWebRequest();
            if (idReq.result != UnityWebRequest.Result.Success) yield break;
            var idData = JsonUtility.FromJson<CognitoIdResponse>(idReq.downloadHandler.text);

            // 2. Get Temporary Credentials
            string credsPayload = "{\"IdentityId\":\"" + idData.IdentityId + "\"}";
            using (UnityWebRequest credReq = CreateCognitoRequest(idUrl, "AWSCognitoIdentityService.GetCredentialsForIdentity", credsPayload))
            {
                yield return credReq.SendWebRequest();
                if (credReq.result != UnityWebRequest.Result.Success) yield break;
                var creds = JsonUtility.FromJson<CredsResponse>(credReq.downloadHandler.text);
                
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

    IEnumerator UploadToS3Routine(string filePath, string accKey, string secKey, string sessToken)
    {
        byte[] data = File.ReadAllBytes(filePath);
        string fileName = Path.GetFileName(filePath);
        string host = $"{bucketName}.s3.{region}.amazonaws.com";
        string endpoint = $"https://{host}/{fileName}";

        DateTime now = DateTime.UtcNow;
        string amzDate = now.ToString("yyyyMMddTHHmmssZ");
        string dateStamp = now.ToString("yyyyMMdd");

        // SigV4 Specifics
        string payloadHash = HashSHA256(data);
        string canonicalHeaders = $"host:{host}\nx-amz-content-sha256:{payloadHash}\nx-amz-date:{amzDate}\nx-amz-security-token:{sessToken}\n";
        string signedHeaders = "host;x-amz-content-sha256;x-amz-date;x-amz-security-token";
        
        string canonicalRequest = $"PUT\n/{fileName}\n\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";
        
        string credentialScope = $"{dateStamp}/{region}/s3/aws4_request";
        string stringToSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{credentialScope}\n{HashSHA256(Encoding.UTF8.GetBytes(canonicalRequest))}";

        byte[] signingKey = GetSignatureKey(secKey, dateStamp, region, "s3");
        string signature = ToHexString(HmacSHA256(signingKey, stringToSign));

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
    private UnityWebRequest CreateCognitoRequest(string url, string target, string json)
    {
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/x-amz-json-1.1");
        request.SetRequestHeader("X-Amz-Target", target);
        return request;
    }

    byte[] GetSignatureKey(string key, string dateStamp, string regionName, string serviceName)
    {
        byte[] kSecret = Encoding.UTF8.GetBytes("AWS4" + key);
        byte[] kDate = HmacSHA256(kSecret, dateStamp);
        byte[] kRegion = HmacSHA256(kDate, regionName);
        byte[] kService = HmacSHA256(kRegion, serviceName);
        return HmacSHA256(kService, "aws4_request");
    }

    string HashSHA256(byte[] data) { using (SHA256 h = SHA256.Create()) return ToHexString(h.ComputeHash(data)); }
    byte[] HmacSHA256(byte[] key, string data) { using (HMACSHA256 h = new HMACSHA256(key)) return h.ComputeHash(Encoding.UTF8.GetBytes(data)); }
    string ToHexString(byte[] data) => BitConverter.ToString(data).Replace("-", "").ToLower();
    #endregion
}

[Serializable] public class CognitoIdResponse { public string IdentityId; }
[Serializable] public class CredsResponse { public CredsDetails Credentials; }
[Serializable] public class CredsDetails { public string AccessKeyId; public string SecretKey; public string SessionToken; }
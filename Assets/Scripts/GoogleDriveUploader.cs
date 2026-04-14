using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Uploads saved JPG frames to Google Drive using a Google Apps Script Web App endpoint.
/// </summary>
public class GoogleDriveUploader : MonoBehaviour
{
    [Header("Google Apps Script Endpoint")]
    [Tooltip("The URL of your deployed Google Apps Script Web App")]
    public string webAppUrl = "https://script.google.com/macros/s/AKfycbxTCTC5GKQKWM6jpDzUYZx7VKtzBAshbq4k0DzFLBFY42qPKp2armijGtTphY8z2lILDw/exec";

    /// <summary>
    /// Uploads a local file to Google Drive.
    /// </summary>
    /// <param name="filePath">Absolute path to the image file.</param>
    public void UploadImage(string filePath)
    {
        if (string.IsNullOrEmpty(webAppUrl) || webAppUrl == "")
        {
            Debug.LogWarning("[GoogleDriveUploader] Web App URL is not set. Cannot upload to Google Drive.");
            return;
        }

        if (File.Exists(filePath))
        {
            StartCoroutine(UploadRoutine(filePath));
        }
    }

    private IEnumerator UploadRoutine(string filePath)
    {
        byte[] imageBytes = File.ReadAllBytes(filePath);
        string base64Image = Convert.ToBase64String(imageBytes);
        string fileName = Path.GetFileName(filePath);

        WWWForm form = new WWWForm();
        form.AddField("file", base64Image);
        form.AddField("name", fileName);
        form.AddField("mimeType", "image/jpeg");

        using (UnityWebRequest www = UnityWebRequest.Post(webAppUrl, form))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[GoogleDriveUploader] Successfully uploaded {fileName} to Google Drive.");
            }
            else
            {
                Debug.LogError($"[GoogleDriveUploader] Failed to upload to Google Drive: {www.error}");
            }
        }
    }
}


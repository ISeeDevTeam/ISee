using UnityEngine;
using System.IO;
using System.Collections;

public class AndroidScreenshotWatcher : MonoBehaviour
{
    private S3Uploader s3Uploader;

    [Header("Settings")]
    [Tooltip("Standard Android path. Beam Pro might also use /storage/emulated/0/DCIM/Screenshots/")]
    public string screenshotPath = "/storage/emulated/0/Pictures/Screenshots/";
    
    // We store the last file we uploaded so we don't upload the same thing twice
    private string lastUploadedFile = "";

    void Start()
    {
        s3Uploader = GetComponent<S3Uploader>();

        // Check for Android Permissions at runtime
        #if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.ExternalStorageRead))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.ExternalStorageRead);
        }
        #endif
    }

    // When the user takes a screenshot, they usually leave the app or a system overlay appears.
    // When they return to your app, this triggers and we check for new files.
    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            Debug.Log("App focused. Checking for new screenshots...");
            CheckForNewScreenshot();
        }
    }

    void CheckForNewScreenshot()
    {
        if (!Directory.Exists(screenshotPath))
        {
            Debug.LogWarning("Screenshot directory not found: " + screenshotPath);
            return;
        }

        // Get all jpg and png files
        string[] files = Directory.GetFiles(screenshotPath, "*.*");
        
        string newestFile = "";
        System.DateTime lastWriteTime = System.DateTime.MinValue;

        foreach (string file in files)
        {
            if (file.EndsWith(".jpg") || file.EndsWith(".png"))
            {
                System.DateTime writeTime = File.GetLastWriteTime(file);
                if (writeTime > lastWriteTime)
                {
                    lastWriteTime = writeTime;
                    newestFile = file;
                }
            }
        }

        // Verification: Is it actually a "new" file?
        if (!string.IsNullOrEmpty(newestFile) && newestFile != lastUploadedFile)
        {
            // Only upload if the file was created in the last 60 seconds 
            // (prevents uploading old library photos on startup)
            double secondsOld = System.DateTime.Now.Subtract(lastWriteTime).TotalSeconds;
            
            if (secondsOld < 60)
            {
                Debug.Log($"New screenshot detected: {newestFile} ({secondsOld}s old)");
                lastUploadedFile = newestFile;
                s3Uploader.UploadScreenshot(newestFile);
            }
        }
        else
        {
            s3Uploader.GetComponent<S3Uploader>().statusText.text = "No new screenshots found.";
        }
    }
}
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.IO;
using AWSSDK.Examples;
using Unity.XR.XREAL; // Use your S3 namespace

public class HandGestureScreenshot : MonoBehaviour
{
    public InputActionReference pinchAction; 
    public S3Example s3Script; // Drag your S3Manager object here in Inspector

    private bool _isCapturing = false;

    private void OnEnable()
    {
        pinchAction.action.performed += ctx => { if(!_isCapturing) StartCoroutine(CaptureRoutine()); };
        pinchAction.action.Enable();
    }

    private IEnumerator CaptureRoutine()
    {
        _isCapturing = true;
        
        XREALPhotoCapture photoCapture = null;
        bool ready = false;
        XREALPhotoCapture.CreateAsync(false, c => { photoCapture = c; ready = true; });
        yield return new WaitUntil(() => ready);

        CameraParameters camParams = new CameraParameters {
            cameraResolutionWidth = 1920,
            cameraResolutionHeight = 1080,
            pixelFormat = CapturePixelFormat.BGRA32
        };

        photoCapture.StartPhotoModeAsync(camParams, result => {
            // Generate unique path
            string path = Path.Combine(Application.persistentDataPath, $"XREAL_{System.DateTime.Now:yyyyMMdd_HHmmss}.jpg");
            
            photoCapture.TakePhotoAsync(path, PhotoCaptureFileOutputFormat.JPG, res => {
                if (res.success)
                {
                    // Call your updated S3 script
                    _ = s3Script.UploadScreenshot(path);
                }
                
                photoCapture.StopPhotoModeAsync(_ => {
                    photoCapture.Dispose();
                    _isCapturing = false;
                });
            });
        });
    }
}
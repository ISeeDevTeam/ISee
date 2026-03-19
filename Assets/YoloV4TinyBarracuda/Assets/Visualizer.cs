using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Klak.TestTools;
using YoloV4Tiny;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using Rect = UnityEngine.Rect;

sealed class Visualizer : MonoBehaviour
{
    #region Editable attributes

    [SerializeField] ImageSource _source = null;
    [SerializeField, Range(0, 1)] float _threshold = 0.5f;
    [SerializeField] ResourceSet _resources = null;
    [SerializeField] RawImage _preview = null;
    [SerializeField] Marker _markerPrefab = null;
    [SerializeField] ARCameraManager _arCameraManager = null;

    #endregion

    #region Internal objects

    ObjectDetector _detector;
    Marker[] _markers = new Marker[50];
    Texture2D _cameraRgbTexture;
    bool _loggedMissingCameraManager;
    Mat _cameraYuv420Mat;
    Mat _cameraRgbMat;
    byte[] _cameraYBuffer;
    byte[] _cameraUBuffer;
    byte[] _cameraVBuffer;

    #endregion

    #region MonoBehaviour implementation

    IEnumerator Start()
    {
        // Request webcam permissions and wait
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        }

        // Auto-find the RawImage child if _preview is not assigned in Inspector
        if (_preview == null)
            _preview = transform.Find("RawCameraImage")?.GetComponent<RawImage>();

        // Safety check to prevent crashing if the object is still missing
        if (_preview == null)
        {
            Debug.LogError("Preview RawImage not found! Please assign it in the Inspector or name the child 'RawCameraImage'.");
            yield break;
        }
        else
        {
            // Start with black screen to distinguish from "working but white" state
            _preview.material = null;
            _preview.enabled = true;
            _preview.texture = null;
            _preview.color = Color.black;
        }
        
        _detector = new ObjectDetector(_resources);
        for (var i = 0; i < _markers.Length; i++)
            _markers[i] = Instantiate(_markerPrefab, _preview.transform);

        TryBindArCameraManager();
            
        // Wait one frame so ImageSource can initialize its output buffer.
        yield return null;
    }

    void OnDisable()
    {
        if (_detector != null) _detector.Dispose();
        DisposeCameraConversionResources();
    }

    void OnDestroy()
    {
        // Disable the source component to stop the webcam
        if (_source != null) _source.enabled = false;

        if (_cameraRgbTexture != null)
        {
            Destroy(_cameraRgbTexture);
            _cameraRgbTexture = null;
        }

        DisposeCameraConversionResources();

        for (var i = 0; i < _markers.Length; i++) Destroy(_markers[i]);
    }

    void OnApplicationQuit()
    {
        if (_source != null) _source.enabled = false;
    }

    void Update()
    {
        // Safety check if initialization failed
        if (_detector == null) return;

        // In Klak.TestTools, webcam/video/camera feeds are exposed via AsTexture.
        // For AR camera sources, we can also read CPU image data and convert YUV->RGB.
        var sourceTexture = ResolveSourceTexture();

        // Avoid processing if the source texture is not ready yet
        if (sourceTexture == null) return;
        
        // Assign the texture to the UI immediately so the user can see the feed
        // regardless of whether the detection logic below succeeds or fails
        if (_preview != null)
        {
            if (_preview.texture != sourceTexture) _preview.texture = sourceTexture;
            _preview.material = null;
            _preview.enabled = true;
            _preview.color = Color.white;

            _preview.uvRect = new Rect(0, 0, 1, 1);
        }

        _detector.ProcessImage(sourceTexture, _threshold);

        var i = 0;
        foreach (var d in _detector.Detections)
        {
            if (i == _markers.Length) break;
            _markers[i++].SetAttributes(d);
        }

        for (; i < _markers.Length; i++) _markers[i].Hide();
    }

    Texture ResolveSourceTexture()
    {
        if (_source != null && _source.SourceType == ImageSourceType.Camera)
        {
            if (_arCameraManager == null)
                TryBindArCameraManager();

            if (TryGetCameraCpuRgbTexture(out var cameraTexture))
                return cameraTexture;
        }

        return _source != null ? _source.AsTexture : null;
    }

    bool TryGetCameraCpuRgbTexture(out Texture texture)
    {
        texture = null;

        if (_arCameraManager == null)
        {
            if (!_loggedMissingCameraManager)
            {
                Debug.LogWarning("Visualizer camera mode requires ARCameraManager for CPU-image YUV to RGB conversion.");
                _loggedMissingCameraManager = true;
            }
            return false;
        }

        if (!_arCameraManager.TryAcquireLatestCpuImage(out var cpuImage))
            return false;

        try
        {
            if (cpuImage.planeCount < 3)
                return false;

            EnsureCameraConversionResources(cpuImage);

            var yPlane = cpuImage.GetPlane(0);
            var uPlane = cpuImage.GetPlane(1);
            var vPlane = cpuImage.GetPlane(2);

            yPlane.data.CopyTo(_cameraYBuffer);
            uPlane.data.CopyTo(_cameraUBuffer);
            vPlane.data.CopyTo(_cameraVBuffer);

            _cameraYuv420Mat.put(0, 0, _cameraYBuffer);
            _cameraYuv420Mat.put(cpuImage.height, 0, _cameraUBuffer);
            _cameraYuv420Mat.put(cpuImage.height + cpuImage.height / 4, 0, _cameraVBuffer);

            Imgproc.cvtColor(_cameraYuv420Mat, _cameraRgbMat, Imgproc.COLOR_YUV2RGB_I420);
            Core.flip(_cameraRgbMat, _cameraRgbMat, 0);
            Utils.matToTexture2D(_cameraRgbMat, _cameraRgbTexture);

            texture = _cameraRgbTexture;
            return true;
        }
        finally
        {
            cpuImage.Dispose();
        }
    }

    void TryBindArCameraManager()
    {
        if (_arCameraManager != null) return;

        if (_source != null && _source.SourceCamera != null)
            _arCameraManager = _source.SourceCamera.GetComponent<ARCameraManager>();

        if (_arCameraManager == null)
            _arCameraManager = FindFirstObjectByType<ARCameraManager>();
    }

    void EnsureCameraConversionResources(XRCpuImage image)
    {
        var width = image.width;
        var height = image.height;

        if (_cameraRgbTexture == null || _cameraRgbTexture.width != width || _cameraRgbTexture.height != height)
        {
            if (_cameraRgbTexture != null) Destroy(_cameraRgbTexture);

            _cameraRgbTexture = new Texture2D(width, height, TextureFormat.RGB24, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        if (_cameraYuv420Mat == null || _cameraYuv420Mat.rows() != height + height / 2 || _cameraYuv420Mat.cols() != width)
        {
            _cameraYuv420Mat?.Dispose();
            _cameraRgbMat?.Dispose();

            _cameraYuv420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
            _cameraRgbMat = new Mat(height, width, CvType.CV_8UC3);
        }

        var yLength = image.GetPlane(0).data.Length;
        var uLength = image.GetPlane(1).data.Length;
        var vLength = image.GetPlane(2).data.Length;

        if (_cameraYBuffer == null || _cameraYBuffer.Length != yLength)
            _cameraYBuffer = new byte[yLength];
        if (_cameraUBuffer == null || _cameraUBuffer.Length != uLength)
            _cameraUBuffer = new byte[uLength];
        if (_cameraVBuffer == null || _cameraVBuffer.Length != vLength)
            _cameraVBuffer = new byte[vLength];
    }

    void DisposeCameraConversionResources()
    {
        _cameraYuv420Mat?.Dispose();
        _cameraYuv420Mat = null;

        _cameraRgbMat?.Dispose();
        _cameraRgbMat = null;

        _cameraYBuffer = null;
        _cameraUBuffer = null;
        _cameraVBuffer = null;
    }


    #endregion
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Klak.TestTools;
using YoloV4Tiny;

sealed class Visualizer : MonoBehaviour
{
    #region Editable attributes

    [SerializeField] ImageSource _source = null;
    [SerializeField, Range(0, 1)] float _threshold = 0.5f;
    [SerializeField] ResourceSet _resources = null;
    [SerializeField] RawImage _preview = null;
    [SerializeField] Marker _markerPrefab = null;

    #endregion

    #region Internal objects

    ObjectDetector _detector;
    Marker[] _markers = new Marker[50];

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
            
        // Wait one frame so ImageSource can initialize its output buffer.
        yield return null;
    }

    void OnDisable()
    {
        if (_detector != null) _detector.Dispose();
    }

    void OnDestroy()
    {
        // Disable the source component to stop the webcam
        if (_source != null) _source.enabled = false;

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
        var sourceTexture = _source != null ? _source.AsTexture : null;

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


    #endregion
}

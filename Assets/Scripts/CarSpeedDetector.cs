using System.Collections.Generic;
using UnityEngine;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.VideoModule;
using OpenCVForUnity.UnityUtils;

/// <summary>
/// Car Speed Detector for Xreal One Pro glasses.
/// Attach this to a GameObject in your Unity scene.
///
/// Requirements:
///   - OpenCV for Unity (Asset Store)
///   - NRealLight SDK (NRSDK) for Xreal glasses
///   - myhaar.xml placed in Assets/StreamingAssets/
///
/// How it works:
///   1. Grabs frames from the Xreal RGB camera via WebCamTexture
///   2. Detects cars using a Haar cascade classifier
///   3. Tracks each car frame-to-frame using Lucas-Kanade optical flow
///   4. Estimates speed from pixel displacement + PPM calibration
///   5. Renders bounding boxes and speed labels via Canvas UI
/// </summary>
public class CarSpeedDetector : MonoBehaviour
{
    // ── Configuration ────────────────────────────────────────────────────────
    [Header("Camera")]
    [Tooltip("Leave empty to use the default/first camera (Xreal RGB cam).")]
    public string cameraDeviceName = "";
    public int captureWidth  = 1280;
    public int captureHeight = 720;

    [Header("Speed Estimation")]
    [Tooltip("Pixels per metre — calibrate this for your camera and scene depth.")]
    public float ppm = 8.8f;

    [Tooltip("Speed zone: only cars whose Y position falls in this band get measured.")]
    public int speedZoneMin = 175;
    public int speedZoneMax = 375;

    [Header("Detection")]
    [Tooltip("Run Haar detection every N frames (higher = faster but may miss cars).")]
    public int detectionInterval = 10;
    public float trackingQualityThreshold = 0.05f; // min optical-flow point fraction

    [Header("Display")]
    public int   boxPadding    = 10;
    public float labelFontSize = 28f;

    // ── Internal state ────────────────────────────────────────────────────────
    private WebCamTexture webCamTexture;
    private CascadeClassifier carCascade;

    // Per-car tracking data
    private Dictionary<int, OpenCVForUnity.CoreModule.Rect> trackedCars   = new();
    private Dictionary<int, Vector2>                         prevCenters   = new();
    private Dictionary<int, float>                           speeds        = new();
    private Dictionary<int, bool>                            speedLocked   = new();
    private int nextCarId = 0;
    private int frameCounter = 0;

    // OpenCV mats
    private Mat   frameMat;
    private Mat   grayMat;
    private Mat   prevGrayMat;
    private Mat   displayMat;
    private Texture2D displayTexture;

    // Optical flow buffers
    private MatOfPoint2f prevPoints = new();
    private MatOfPoint2f nextPoints = new();
    private MatOfByte    status     = new();
    private MatOfFloat   err        = new();

    // UI overlay
    [Header("UI")]
    [Tooltip("RawImage component used to display the processed camera feed.")]
    public UnityEngine.UI.RawImage displayImage;
    [Tooltip("Parent RectTransform where speed label prefabs are spawned.")]
    public RectTransform           labelContainer;
    [Tooltip("Prefab with a Text or TextMeshPro component for speed labels.")]
    public GameObject              speedLabelPrefab;

    private Dictionary<int, GameObject> labelObjects = new();

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Start()
    {
        InitCamera();
        LoadCascade();
    }

    void Update()
    {
        if (webCamTexture == null || !webCamTexture.didUpdateThisFrame) return;

        // Grab frame into OpenCV Mat
        Utils.webCamTextureToMat(webCamTexture, frameMat);
        frameMat.copyTo(displayMat);

        Imgproc.cvtColor(frameMat, grayMat, Imgproc.COLOR_RGBA2GRAY);

        frameCounter++;

        // ── Detect new cars ──────────────────────────────────────────────────
        if (frameCounter % detectionInterval == 0)
            DetectNewCars();

        // ── Track existing cars with optical flow ────────────────────────────
        if (trackedCars.Count > 0 && !prevGrayMat.empty())
            TrackCars();

        // ── Draw results ─────────────────────────────────────────────────────
        DrawOverlays();

        // ── Push frame to display ────────────────────────────────────────────
        Utils.matToTexture2D(displayMat, displayTexture);
        if (displayImage != null)
            displayImage.texture = displayTexture;

        // Save current gray for next frame
        grayMat.copyTo(prevGrayMat);
    }

    void OnDestroy()
    {
        webCamTexture?.Stop();
        frameMat?.Dispose();
        grayMat?.Dispose();
        prevGrayMat?.Dispose();
        displayMat?.Dispose();
        carCascade?.Dispose();
        prevPoints?.Dispose();
        nextPoints?.Dispose();
        status?.Dispose();
        err?.Dispose();
    }

    // ── Initialisation ────────────────────────────────────────────────────────

    void InitCamera()
    {
        // Pick camera — on Xreal glasses the RGB passthrough camera is usually index 0
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            Debug.LogError("[CarSpeedDetector] No camera devices found.");
            return;
        }

        string selectedDevice = devices[0].name;
        if (!string.IsNullOrEmpty(cameraDeviceName))
        {
            foreach (var d in devices)
                if (d.name == cameraDeviceName) { selectedDevice = d.name; break; }
        }

        webCamTexture = new WebCamTexture(selectedDevice, captureWidth, captureHeight, 30);
        webCamTexture.Play();
        Debug.Log($"[CarSpeedDetector] Camera started: {selectedDevice}");

        frameMat    = new Mat(captureHeight, captureWidth, CvType.CV_8UC4);
        grayMat     = new Mat(captureHeight, captureWidth, CvType.CV_8UC1);
        prevGrayMat = new Mat(captureHeight, captureWidth, CvType.CV_8UC1);
        displayMat  = new Mat(captureHeight, captureWidth, CvType.CV_8UC4);
        displayTexture = new Texture2D(captureWidth, captureHeight, TextureFormat.RGBA32, false);
    }

    void LoadCascade()
    {
        // myhaar.xml must be in Assets/StreamingAssets/
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "myhaar.xml");

#if UNITY_ANDROID && !UNITY_EDITOR
        // On Android StreamingAssets are inside the APK — must copy to persistentDataPath first
        path = CopyStreamingAssetToCache("myhaar.xml");
#endif

        if (!System.IO.File.Exists(path))
        {
            Debug.LogError($"[CarSpeedDetector] myhaar.xml not found at: {path}\n" +
                           "Place myhaar.xml in Assets/StreamingAssets/");
            return;
        }

        carCascade = new CascadeClassifier();
        if (!carCascade.load(path))
            Debug.LogError("[CarSpeedDetector] Failed to load Haar cascade.");
        else
            Debug.Log("[CarSpeedDetector] Haar cascade loaded successfully.");
    }

    // ── Detection ─────────────────────────────────────────────────────────────

    void DetectNewCars()
    {
        using var cars = new MatOfRect();
        carCascade.detectMultiScale(grayMat, cars, 1.1, 13,
            0 | Objdetect.CASCADE_SCALE_IMAGE, new Size(24, 24), new Size());

        foreach (var rect in cars.toArray())
        {
            if (!OverlapsExistingTracker(rect))
            {
                trackedCars[nextCarId]  = rect;
                prevCenters[nextCarId]  = RectCenter(rect);
                speeds[nextCarId]       = 0f;
                speedLocked[nextCarId]  = false;
                Debug.Log($"[CarSpeedDetector] New car tracked: ID {nextCarId}");
                nextCarId++;
            }
        }
    }

    bool OverlapsExistingTracker(OpenCVForUnity.CoreModule.Rect newRect)
    {
        foreach (var kvp in trackedCars)
        {
            var existing = kvp.Value;
            // Simple IoU-style centre-in-rect overlap check
            Vector2 nc = RectCenter(newRect);
            Vector2 ec = RectCenter(existing);
            if (Mathf.Abs(nc.x - ec.x) < (newRect.width  + existing.width)  * 0.5f &&
                Mathf.Abs(nc.y - ec.y) < (newRect.height + existing.height) * 0.5f)
                return true;
        }
        return false;
    }

    // ── Tracking (Lucas-Kanade sparse optical flow) ───────────────────────────

    void TrackCars()
    {
        if (prevGrayMat.empty() || trackedCars.Count == 0) return;

        // Build list of points to track (one centre point per car)
        var ids    = new List<int>(trackedCars.Keys);
        var points = new List<Point>();
        foreach (int id in ids)
            points.Add(new Point(prevCenters[id].x, prevCenters[id].y));

        prevPoints.fromList(points);

        Video.calcOpticalFlowPyrLK(
            prevGrayMat, grayMat,
            prevPoints, nextPoints,
            status, err,
            new Size(21, 21), 3);

        var nextList   = nextPoints.toList();
        var statusList = status.toList();

        var toRemove = new List<int>();

        for (int i = 0; i < ids.Count; i++)
        {
            int id = ids[i];
            if (i >= statusList.Count || statusList[i] == 0)
            {
                toRemove.Add(id);
                continue;
            }

            Point  np     = nextList[i];
            Vector2 newCenter = new Vector2((float)np.x, (float)np.y);
            Vector2 oldCenter = prevCenters[id];

            // Update bounding rect position
            var oldRect = trackedCars[id];
            trackedCars[id] = new OpenCVForUnity.CoreModule.Rect(
                (int)(np.x - oldRect.width  * 0.5f),
                (int)(np.y - oldRect.height * 0.5f),
                oldRect.width, oldRect.height);

            // Estimate speed if not yet locked and inside measurement zone
            if (!speedLocked[id] && newCenter.y >= speedZoneMin && newCenter.y <= speedZoneMax)
            {
                float dPixels = Vector2.Distance(newCenter, oldCenter);
                float dMeters = dPixels / ppm;
                // Speed in mph: d_meters * fps * 2.23694
                float fps = webCamTexture.requestedFPS > 0 ? webCamTexture.requestedFPS : 30f;
                float rawSpeed = dMeters * fps * 2.23694f;

                // Exponential smoothing
                speeds[id]   = 0.4f * rawSpeed + 0.6f * speeds[id];
                speedLocked[id] = true;
                Debug.Log($"[CarSpeedDetector] Car {id}: {speeds[id]:F1} mph");
            }

            prevCenters[id] = newCenter;
        }

        foreach (int id in toRemove)
        {
            Debug.Log($"[CarSpeedDetector] Lost car ID {id}");
            trackedCars.Remove(id);
            prevCenters.Remove(id);
            speeds.Remove(id);
            speedLocked.Remove(id);
            if (labelObjects.TryGetValue(id, out var lbl))
            {
                Destroy(lbl);
                labelObjects.Remove(id);
            }
        }
    }

    // ── Drawing ───────────────────────────────────────────────────────────────

    void DrawOverlays()
    {
        // Draw zone lines
        Imgproc.line(displayMat,
            new Point(0, speedZoneMin), new Point(captureWidth, speedZoneMin),
            new Scalar(0, 0, 255, 255), 2);
        Imgproc.line(displayMat,
            new Point(0, speedZoneMax), new Point(captureWidth, speedZoneMax),
            new Scalar(0, 0, 255, 255), 2);

        foreach (var kvp in trackedCars)
        {
            int id   = kvp.Key;
            var rect = kvp.Value;

            // Padded bounding box
            int x1 = Mathf.Max(rect.x - boxPadding, 0);
            int y1 = Mathf.Max(rect.y - boxPadding, 0);
            int x2 = Mathf.Min(rect.x + rect.width  + boxPadding, captureWidth);
            int y2 = Mathf.Min(rect.y + rect.height + boxPadding, captureHeight);

            Imgproc.rectangle(displayMat,
                new Point(x1, y1), new Point(x2, y2),
                new Scalar(0, 255, 0, 255), 3);

            // Speed label
            if (speeds.TryGetValue(id, out float spd) && spd > 0)
            {
                string label = $"{(int)spd} mph";
                Imgproc.putText(displayMat, label,
                    new Point(x1, Mathf.Max(y1 - 8, 15)),
                    Imgproc.FONT_HERSHEY_SIMPLEX, 0.8, new Scalar(255, 255, 255, 255), 2);
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    Vector2 RectCenter(OpenCVForUnity.CoreModule.Rect r)
        => new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.5f);

#if UNITY_ANDROID && !UNITY_EDITOR
    string CopyStreamingAssetToCache(string filename)
    {
        string dest = System.IO.Path.Combine(Application.persistentDataPath, filename);
        if (!System.IO.File.Exists(dest))
        {
            // Use UnityWebRequest synchronously via a coroutine wrapper or
            // OpenCV's Utils.getFilePath helper (recommended)
            Utils.getFilePathAsync(filename, (path) => { }, null);
            dest = Utils.getFilePath(filename);
        }
        return dest;
    }
#endif
}

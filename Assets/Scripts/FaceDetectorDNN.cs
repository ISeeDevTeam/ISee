using UnityEngine;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.DnnModule;
using System.Collections.Generic;
using System.IO;
using UnityEngine.UI;
using Rect = UnityEngine.Rect;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// DNN-based face detector (SSD ResNet-10).
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable face detection.
    ///
    /// Required files in StreamingAssets:
    ///   - deploy.prototxt
    ///   - res10_300x300_ssd_iter_140000_fp16.caffemodel
    /// </summary>
    public class FaceDetectorDNN : MonoBehaviour, IDetector
    {
        // -------------------------------------------------------------------------
        // Inspector
        // -------------------------------------------------------------------------
        [Header("DNN Model Files (StreamingAssets)")]
        public string protoFile  = "deploy.prototxt";
        public string modelFile  = "res10_300x300_ssd_iter_140000_fp16.caffemodel";

        [Header("Detection")]
        [Range(0f, 1f)]
        public float confidenceThreshold = 0.5f;

        [Header("Notifications")]
        [Tooltip("Optional PopupController to show a notification on first detection.")]
        public PopupController popupController;
        public string detectedMessage = "Face detected";

        [Header("UI Feedback")]
        [Tooltip("Person icon UI Image piece to blink when a face is detected.")]
        public Image personIcon;

        // -------------------------------------------------------------------------
        // Private state
        // -------------------------------------------------------------------------
        private Net  m_Net;
        private Mat  m_ResizedMat;   // 300×300 scratch buffer for DNN input

        private int  m_OriginalWidth;
        private int  m_OriginalHeight;

        private List<DetectedFace> m_LastFaces = new List<DetectedFace>();
        private bool               m_WasPresent;

        private float blinkTimer = 0f;
        private bool isIconVisible = false;
        private float absenceTimer = 0f;

        // -------------------------------------------------------------------------
        // Public face struct (useful if other systems want to query results)
        // -------------------------------------------------------------------------
        public struct DetectedFace
        {
            public float confidence;
            public Rect  rect;

            /// <summary>
            /// Creates a face detection result with confidence and bounding rectangle.
            /// </summary>
            /// <param name="confidence">Detection confidence in the range 0 to 1.</param>
            /// <param name="rect">Detected face bounds in original frame coordinates.</param>
            public DetectedFace(float confidence, Rect rect)
            {
                /* <summary>Snippet: persist confidence and bounding rectangle into immutable detection payload.</summary> */
                this.confidence = confidence;
                this.rect       = rect;
            }
        }

        // -------------------------------------------------------------------------
        // IDetector
        // -------------------------------------------------------------------------
        /// <summary>
        /// Initializes DNN runtime state using the source frame dimensions.
        /// </summary>
        /// <param name="width">Original frame width in pixels.</param>
        /// <param name="height">Original frame height in pixels.</param>
        public void Initialize(int width, int height)
        {
            /* <summary>Snippet: cache source frame dimensions and allocate fixed-size model input buffer.</summary> */
            m_OriginalWidth  = width;
            m_OriginalHeight = height;
            m_ResizedMat     = new Mat(300, 300, CvType.CV_8UC3);

            /* <summary>Snippet: load Caffe network once during detector initialization.</summary> */
            LoadModel();
        }

        /// <summary>
        /// Runs face detection for the current frame and draws overlays in-place.
        /// </summary>
        /// <param name="rgbMat">Current RGB camera frame.</param>
        public bool ProcessFrame(Mat rgbMat)
        {
            /* <summary>Snippet: abort frame processing until the network has been loaded successfully.</summary> */
            if (m_Net == null || m_Net.empty())
                return false;

            /* <summary>Snippet: resize frame to 300x300 detector input space before inference.</summary> */
            Imgproc.resize(rgbMat, m_ResizedMat, new Size(300, 300));

            /* <summary>Snippet: run inference, then draw decoded detections back onto full-resolution frame.</summary> */
            m_LastFaces = RunDetection(m_ResizedMat);

            DrawFaces(rgbMat, m_LastFaces);

            /* <summary>Snippet: emit one-shot popup when detections transition from absent to present.</summary> */
            if (popupController != null)
            {
                if (m_LastFaces.Count > 0 && !m_WasPresent)
                    popupController.ShowIfNotVisible(
                        string.IsNullOrEmpty(detectedMessage) ? null : detectedMessage);
            }

            bool hasFace = m_LastFaces.Count > 0;
            m_WasPresent = hasFace;
            return hasFace;
        }

        private void Update()
        {
            if (personIcon == null) return;

            if (m_WasPresent)
            {
                absenceTimer = 0f;
                blinkTimer += Time.deltaTime;
                if (blinkTimer >= 1f)
                {
                    blinkTimer = 0f;
                    isIconVisible = !isIconVisible;
                    personIcon.enabled = isIconVisible;
                }
            }
            else
            {
                absenceTimer += Time.deltaTime;
                if (absenceTimer >= 2f)
                {
                    if (personIcon.enabled)
                    {
                        personIcon.enabled = false;
                        isIconVisible = false;
                        blinkTimer = 0f;
                    }
                }
            }
        }

        /// <summary>
        /// Releases DNN network and temporary Mats allocated by this detector.
        /// </summary>
        public void Dispose()
        {
            /* <summary>Snippet: release all OpenCV DNN and temporary Mat resources.</summary> */
            m_ResizedMat?.Dispose();
            m_Net?.Dispose();
        }

        // -------------------------------------------------------------------------
        // Detection
        // -------------------------------------------------------------------------
        /// <summary>
        /// Executes network inference on a 300x300 RGB image and decodes face boxes.
        /// </summary>
        /// <param name="resized300">Pre-resized detector input frame.</param>
        /// <returns>List of detected faces that pass the configured confidence threshold.</returns>
        private List<DetectedFace> RunDetection(Mat resized300)
        {
            var faces = new List<DetectedFace>();

            /* <summary>Snippet: build OpenCV DNN blob and execute a forward pass.</summary> */
            Mat blob = Dnn.blobFromImage(resized300, 1.0,
                new Size(300, 300), new Scalar(104, 177, 123), false, false);

            m_Net.setInput(blob);
            Mat detections = m_Net.forward();

            int count = detections.size(2);
            float[] row = new float[7];

            /* <summary>Snippet: decode SSD rows into clamped image-space rectangles above confidence threshold.</summary> */
            for (int i = 0; i < count; i++)
            {
                detections.get(new int[] { 0, 0, i, 0 }, row);
                float conf = row[2];
                if (conf < confidenceThreshold) continue;

                float x1 = Mathf.Clamp(row[3] * m_OriginalWidth,  0, m_OriginalWidth  - 1);
                float y1 = Mathf.Clamp(row[4] * m_OriginalHeight, 0, m_OriginalHeight - 1);
                float x2 = Mathf.Clamp(row[5] * m_OriginalWidth,  0, m_OriginalWidth  - 1);
                float y2 = Mathf.Clamp(row[6] * m_OriginalHeight, 0, m_OriginalHeight - 1);

                float w = x2 - x1;
                float h = y2 - y1;
                if (w <= 0 || h <= 0) continue;

                faces.Add(new DetectedFace(conf, new Rect(x1, y1, w, h)));
            }

            /* <summary>Snippet: dispose transient inference tensors before returning decoded results.</summary> */
            blob.Dispose();
            detections.Dispose();

            return faces;
        }

        // -------------------------------------------------------------------------
        // Drawing
        // -------------------------------------------------------------------------
        /// <summary>
        /// Draws bounding boxes and confidence labels for each detected face.
        /// </summary>
        /// <param name="rgb">Output RGB frame to annotate.</param>
        /// <param name="faces">Detected faces in original-frame coordinates.</param>
        private void DrawFaces(Mat rgb, List<DetectedFace> faces)
        {
            /* <summary>Snippet: configure shared font and padding constants for all face label overlays.</summary> */
            const int    fontFace  = Imgproc.FONT_HERSHEY_SIMPLEX;
            const double fontScale = 0.3;
            const int    thickness = 1;
            const int    padding   = 3;

            foreach (var face in faces)
            {
                // Bounding box
                Imgproc.rectangle(rgb,
                    new Point(face.rect.x, face.rect.y),
                    new Point(face.rect.x + face.rect.width, face.rect.y + face.rect.height),
                    new Scalar(0, 255, 0), thickness); // green

                // Label
                /* <summary>Snippet: compute label background rectangle and clamp it to frame bounds.</summary> */
                string label        = $"Person {face.confidence * 100f:F1}%";
                int[]  baseLineArr  = new int[1];
                Size   textSize     = Imgproc.getTextSize(label, fontFace, fontScale, thickness, baseLineArr);
                int    baseLine     = baseLineArr[0];

                double bgX = face.rect.x;
                double bgY = face.rect.y - textSize.height - baseLine - padding;
                if (bgY < 0) bgY = face.rect.y + face.rect.height + padding;

                Point bgTl = new Point(
                    Mathf.Clamp((float)bgX,                            0, rgb.cols() - 1),
                    Mathf.Clamp((float)bgY,                            0, rgb.rows() - 1));
                Point bgBr = new Point(
                    Mathf.Clamp((float)(bgX + textSize.width + padding * 2), 0, rgb.cols() - 1),
                    Mathf.Clamp((float)(bgY + textSize.height + baseLine + padding), 0, rgb.rows() - 1));

                /* <summary>Snippet: render solid label background then draw confidence text on top.</summary> */
                Imgproc.rectangle(rgb, bgTl, bgBr, new Scalar(0, 0, 0), -1);
                Imgproc.putText(rgb, label,
                    new Point(bgTl.x + padding, bgBr.y - baseLine - padding / 2d),
                    fontFace, fontScale, new Scalar(0, 255, 0), thickness); // green
            }
        }

        // -------------------------------------------------------------------------
        // Model loading (handles Android StreamingAssets)
        // -------------------------------------------------------------------------
        /// <summary>
        /// Loads the face detector model files and configures OpenCV DNN backend/target.
        /// </summary>
        private void LoadModel()
        {
            /* <summary>Snippet: resolve model/prototxt paths from StreamingAssets with Android copy fallback.</summary> */
            string protoPath = Path.Combine(Application.streamingAssetsPath, protoFile);
            string modelPath = Path.Combine(Application.streamingAssetsPath, modelFile);

#if UNITY_ANDROID && !UNITY_EDITOR
            string protoDest = Path.Combine(Application.persistentDataPath, protoFile);
            string modelDest = Path.Combine(Application.persistentDataPath, modelFile);

            if (!File.Exists(protoDest))
                File.WriteAllBytes(protoDest, ReadStreamingAsset(protoPath));
            if (!File.Exists(modelDest))
                File.WriteAllBytes(modelDest, ReadStreamingAsset(modelPath));

            protoPath = protoDest;
            modelPath = modelDest;
#endif

            /* <summary>Snippet: load Caffe net and configure OpenCV backend/target for CPU inference.</summary> */
            m_Net = Dnn.readNetFromCaffe(protoPath, modelPath);
            if (m_Net == null || m_Net.empty())
            {
                Debug.LogError($"[FaceDetector] Failed to load model: {modelPath}");
                return;
            }

            m_Net.setPreferableBackend(Dnn.DNN_BACKEND_OPENCV);
            m_Net.setPreferableTarget(Dnn.DNN_TARGET_CPU);
            Debug.Log("[FaceDetector] DNN model loaded successfully.");
        }

        /// <summary>
        /// Reads a file from StreamingAssets into memory.
        /// </summary>
        /// <param name="path">Absolute or platform-specific StreamingAssets path.</param>
        /// <returns>Raw file bytes loaded by UnityWebRequest.</returns>
        private static byte[] ReadStreamingAsset(string path)
        {
            /* <summary>Snippet: pull file bytes from StreamingAssets using UnityWebRequest.</summary> */
            using var www = new UnityEngine.Networking.UnityWebRequest(path);
            www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            var op = www.SendWebRequest();
            while (!op.isDone) { }
            if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                Debug.LogError("Failed to read streaming asset: " + path);
            return www.downloadHandler.data;
        }
    }
}
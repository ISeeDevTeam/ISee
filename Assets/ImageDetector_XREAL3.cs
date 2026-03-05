using UnityEngine;
using UnityEngine.UI;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

namespace Unity.XR.XREAL.Samples
{
    public class ImageDetector_XREAL3 : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField]
        private RawImage m_OutputImage; // assign in Inspector

        [Header("Detection Settings")]
        [Tooltip("Haar Cascade XML filename inside Assets/StreamingAssets/")]
        [SerializeField]
        private string m_CascadeFileName = "haarcascade_frontalface_default.xml";

        [Tooltip("Scale factor for detection (1.1 = 10% size reduction per scale)")]
        [Range(1.01f, 2.0f)]
        [SerializeField]
        private double m_ScaleFactor = 1.1;

        [Tooltip("Minimum number of neighbor rectangles to retain a detection")]
        [Range(1, 10)]
        [SerializeField]
        private int m_MinNeighbors = 3;

        [Tooltip("Minimum detection size in pixels")]
        [SerializeField]
        private Vector2Int m_MinDetectionSize = new Vector2Int(50, 50);

        [Tooltip("Maximum detection size in pixels")]
        [SerializeField]
        private Vector2Int m_MaxDetectionSize = new Vector2Int(500, 500);

        [Tooltip("Color of bounding box drawn around detections")]
        [SerializeField]
        private Color m_DetectionColor = Color.green;

        [Tooltip("Thickness of bounding box lines")]
        [Range(1, 10)]
        [SerializeField]
        private int m_LineThickness = 3;

        [Tooltip("Only run detection every N frames (higher = better performance)")]
        [Range(1, 10)]
        [SerializeField]
        private int m_DetectionInterval = 4;

        // ── Private fields ───────────────────────────────────────────────────────

        private XREALRGBCameraTexture m_RGBCameraTexture;
        private CascadeClassifier m_Cascade;
        private Mat m_GrayMat;
        private Mat m_RGBAMat;
        private MatOfRect m_Detections;
        private Texture2D m_OutputTexture;
        private int m_FrameCount = 0;

        // ── Unity Lifecycle ──────────────────────────────────────────────────────

        void Start()
        {
            // Start the XREAL Eye RGB camera
            m_RGBCameraTexture = XREALRGBCameraTexture.CreateSingleton();

            // Load cascade classifier from StreamingAssets
            string cascadePath = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                m_CascadeFileName
            );

            Debug.Log($"[ImageDetector] Loading cascade from: {cascadePath}");
            m_Cascade = new CascadeClassifier(cascadePath);

            if (m_Cascade.empty())
            {
                Debug.LogError("[ImageDetector] Cascade failed to load! " +
                               "Check the XML is in Assets/StreamingAssets/");
            }
            else
            {
                Debug.Log("[ImageDetector] Cascade loaded successfully.");
            }

            m_Detections = new MatOfRect();
        }

        void Update()
        {
            // Only run every m_DetectionInterval frames for performance
            m_FrameCount++;
            if (m_FrameCount % m_DetectionInterval != 0) return;

            // Get YUV textures from the XREAL Eye camera
            var yuvTextures = m_RGBCameraTexture.GetYUVFormatTextures();
            Texture2D yTex = yuvTextures[0] as Texture2D;
            if (yTex == null) return;

            // Initialize mats and output texture once we know the camera resolution
            if (m_GrayMat == null)
            {
                m_GrayMat      = new Mat(yTex.height, yTex.width, CvType.CV_8UC1);
                m_RGBAMat      = new Mat(yTex.height, yTex.width, CvType.CV_8UC4);
                m_OutputTexture = new Texture2D(yTex.width, yTex.height, TextureFormat.RGBA32, false);

                if (m_OutputImage != null)
                    m_OutputImage.texture = m_OutputTexture;

                Debug.Log($"[ImageDetector] Camera resolution: {yTex.width}x{yTex.height}");
            }

            // Y plane → grayscale Mat for detection
            Utils.texture2DToMat(yTex, m_GrayMat);

            // Convert grayscale → RGBA so we can draw colored rectangles on it
            Imgproc.cvtColor(m_GrayMat, m_RGBAMat, Imgproc.COLOR_GRAY2RGBA);

            // Run detection
            m_Cascade.detectMultiScale(
                m_GrayMat,
                m_Detections,
                scaleFactor: m_ScaleFactor,
                minNeighbors: m_MinNeighbors,
                flags: 0,
                minSize: new Size(m_MinDetectionSize.x, m_MinDetectionSize.y),
                maxSize: new Size(m_MaxDetectionSize.x, m_MaxDetectionSize.y)
            );

            // Draw bounding box around each detection
            Scalar boxColor = new Scalar(
                m_DetectionColor.r * 255,
                m_DetectionColor.g * 255,
                m_DetectionColor.b * 255,
                255
            );

            OpenCVForUnity.CoreModule.Rect[] results = m_Detections.toArray();
            foreach (var detection in results)
            {
                Imgproc.rectangle(
                    m_RGBAMat,
                    new Point(detection.x, detection.y),
                    new Point(detection.x + detection.width, detection.y + detection.height),
                    boxColor,
                    m_LineThickness
                );

                Imgproc.putText(
                    m_RGBAMat,
                    "Detected",
                    new Point(detection.x, detection.y - 5),
                    Imgproc.FONT_HERSHEY_SIMPLEX,
                    0.6,
                    boxColor,
                    2
                );
            }

            if (results.Length > 0)
                Debug.Log($"[ImageDetector] {results.Length} detection(s) found.");

            // Write result back to texture and display it
            Utils.matToTexture2D(m_RGBAMat, m_OutputTexture);
        }

        void OnDestroy()
        {
            m_Cascade?.Dispose();
            m_GrayMat?.Dispose();
            m_RGBAMat?.Dispose();
            m_Detections?.Dispose();
        }
    }
}
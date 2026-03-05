using UnityEngine;
using UnityEngine.UI;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

namespace Unity.XR.XREAL.Samples
{
    public class ImageDetectionRGB : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField]
        private RawImage m_OutputImage;

        [Header("Detection Settings")]
        [SerializeField]
        private string m_CascadeFileName = "haarcascade_frontalface_default.xml";

        [Range(1.01f, 2.0f)]
        [SerializeField]
        private double m_ScaleFactor = 1.1;

        [Range(1, 10)]
        [SerializeField]
        private int m_MinNeighbors = 3;

        [SerializeField]
        private Vector2Int m_MinDetectionSize = new Vector2Int(50, 50);

        [SerializeField]
        private Vector2Int m_MaxDetectionSize = new Vector2Int(500, 500);

        [SerializeField]
        private Color m_DetectionColor = Color.green;

        [Range(1, 10)]
        [SerializeField]
        private int m_LineThickness = 3;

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
            m_RGBCameraTexture = XREALRGBCameraTexture.CreateSingleton();

            string cascadePath = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                m_CascadeFileName
            );

            Debug.Log($"[ImageDetection] Loading cascade from: {cascadePath}");
            m_Cascade = new CascadeClassifier(cascadePath);

            if (m_Cascade.empty())
            {
                Debug.LogError("[ImageDetection] Cascade file failed to load! Check StreamingAssets folder.");
            }
            else
            {
                Debug.Log("[ImageDetection] Cascade loaded successfully.");
            }

            m_Detections = new MatOfRect();
        }

        void Update()
        {
            m_FrameCount++;
            if (m_FrameCount % m_DetectionInterval != 0) return;

            var yuvTextures = m_RGBCameraTexture.GetYUVFormatTextures();
            Texture2D yTex = yuvTextures[0] as Texture2D;
            if (yTex == null) return;

            if (m_GrayMat == null)
            {
                m_GrayMat       = new Mat(yTex.height, yTex.width, CvType.CV_8UC1);
                m_RGBAMat       = new Mat(yTex.height, yTex.width, CvType.CV_8UC4);
                m_OutputTexture = new Texture2D(yTex.width, yTex.height, TextureFormat.RGBA32, false);

                if (m_OutputImage != null)
                    m_OutputImage.texture = m_OutputTexture;

                Debug.Log($"[ImageDetection] Camera resolution: {yTex.width}x{yTex.height}");
            }

            Utils.texture2DToMat(yTex, m_GrayMat);
            Imgproc.cvtColor(m_GrayMat, m_RGBAMat, Imgproc.COLOR_GRAY2RGBA);

            m_Cascade.detectMultiScale(
                m_GrayMat,
                m_Detections,
                scaleFactor: m_ScaleFactor,
                minNeighbors: m_MinNeighbors,
                flags: 0,
                minSize: new Size(m_MinDetectionSize.x, m_MinDetectionSize.y),
                maxSize: new Size(m_MaxDetectionSize.x, m_MaxDetectionSize.y)
            );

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
            }

            if (results.Length > 0)
                Debug.Log($"[ImageDetection] {results.Length} detection(s) found.");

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
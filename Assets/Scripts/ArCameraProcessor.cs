using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using OpenCVForUnity.UnityIntegration;

using System.Collections.Generic;
using System.Linq;
using Rect = UnityEngine.Rect;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Central camera processor. Owns YUV→RGB conversion and delegates detection
    /// to any number of <see cref="IDetector"/> components attached to this GameObject
    /// (or its children).
    ///
    /// To add a new detection type:
    ///   1. Create a MonoBehaviour that implements <see cref="IDetector"/>.
    ///   2. Add it to the same GameObject (or a child) in the Inspector.
    ///   ARCameraProcessor will discover it automatically via GetComponentsInChildren.
    /// </summary>
    [DefaultExecutionOrder(-10)] // Run before detector MonoBehaviours
    public class ARCameraProcessor : MonoBehaviour
    {
        // -------------------------------------------------------------------------
        // Inspector
        // -------------------------------------------------------------------------
        [Header("AR Foundation")]
        [SerializeField] private ARCameraManager m_CameraManager;

        [Header("Output")]
        [SerializeField] private RawImage m_OutputImage;

        [Header("Detection")]
        [Tooltip("How many times per second to run the detectors (e.g. 10 = every 100 ms).")]
        [SerializeField] private float m_DetectionFPS = 10f;

        // -------------------------------------------------------------------------
        // Private state
        // -------------------------------------------------------------------------
        private Texture2D m_OutputTexture;

        private Mat m_YUV420Mat;
        private Mat m_RGBMat;

        private byte[] m_YBuffer;
        private byte[] m_UBuffer;
        private byte[] m_VBuffer;

        private bool m_Initialized;
        private float m_LastDetectionTime;

        /// <summary>All IDetector implementations found on this GameObject and its children.</summary>
        private List<IDetector> m_Detectors = new List<IDetector>();

        // -------------------------------------------------------------------------
        // Unity lifecycle
        // -------------------------------------------------------------------------
        /// <summary>
        /// Collects enabled detector components and subscribes to AR camera frame callbacks.
        /// </summary>
        void OnEnable()
        {
            /* <summary>Snippet: reset detector cache so stale references from previous enable cycles are dropped.</summary> */
            // Collect every IDetector on this GO and its children (includes self)
            m_Detectors.Clear();
            // m_Detectors.AddRange(
            //     GetComponentsInChildren<IDetector>(includeInactive: true)
            //         .Where(d  => (d as Behaviour)?.enabled ?? false)    
            // );

            /* <summary>Snippet: register only enabled Behaviour-backed detectors discovered in the hierarchy.</summary> */
            foreach (var detector in GetComponentsInChildren<IDetector>(includeInactive: true))
            {
                if (detector is Behaviour b && b.enabled)
                {
                    m_Detectors.Add(detector);
                }
            }

            /* <summary>Snippet: subscribe to AR camera frame events only when the camera manager is assigned.</summary> */
            if (m_CameraManager != null)
                m_CameraManager.frameReceived += OnCameraFrameReceived;
        }

        /// <summary>
        /// Unsubscribes frame callbacks and releases detector and OpenCV resources.
        /// </summary>
        void OnDisable()
        {
            /* <summary>Snippet: detach frame callback to stop camera processing while disabled.</summary> */
            if (m_CameraManager != null)
                m_CameraManager.frameReceived -= OnCameraFrameReceived;

            /* <summary>Snippet: release detector-owned resources through the IDetector lifecycle contract.</summary> */
            foreach (var d in m_Detectors)
                d.Dispose();

            m_YUV420Mat?.Dispose();
            m_RGBMat?.Dispose();

            /* <summary>Snippet: free preview texture and reset initialization state for next enable.</summary> */
            if (m_OutputTexture != null)
            {
                Destroy(m_OutputTexture);
                m_OutputTexture = null;
            }

            m_Initialized = false;
        }

        // -------------------------------------------------------------------------
        // Camera frame callback
        // -------------------------------------------------------------------------
        /// <summary>
        /// Handles AR camera frame notifications and acquires the latest CPU image.
        /// </summary>
        /// <param name="args">Frame event metadata from AR Foundation.</param>
        void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            /* <summary>Snippet: acquire the latest CPU image and skip processing when acquisition fails.</summary> */
            if (!m_CameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
                return;

            try
            {
                /* <summary>Snippet: process the acquired image while guaranteeing disposal in finally.</summary> */
                ProcessCameraImage(image);
            }
            finally
            {
                image.Dispose();
            }
        }

        // -------------------------------------------------------------------------
        // Frame processing
        // -------------------------------------------------------------------------
        /// <summary>
        /// Converts the incoming YUV camera image to RGB, runs enabled detectors,
        /// and updates the preview texture.
        /// </summary>
        /// <param name="image">Latest CPU camera image from AR Foundation.</param>
        void ProcessCameraImage(XRCpuImage image)
        {
            /* <summary>Snippet: guard against unsupported camera formats that do not expose YUV planes.</summary> */
            if (image.planeCount < 3)
                return;

            int width  = image.width;
            int height = image.height;

            // ------------------------------------------------------------------
            // One-time initialization
            // ------------------------------------------------------------------
            if (!m_Initialized)
            {
                /* <summary>Snippet: allocate Mats and texture once using the camera's native resolution.</summary> */
                m_YUV420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat    = new Mat(height, width, CvType.CV_8UC3);

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);

                if (m_OutputImage != null)
                {
                    m_OutputImage.texture = m_OutputTexture;
                    m_OutputImage.uvRect  = new Rect(0f, 0f, 1f, 1f);

                    // Resize the RawImage to match the camera's native aspect ratio
                    var rt = m_OutputImage.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        float h = rt.sizeDelta.y;
                        if (Mathf.Approximately(h, 0f)) h = rt.rect.height;
                        if (Mathf.Approximately(h, 0f)) h = 720f;

                        rt.sizeDelta = new Vector2(h * ((float)width / height), h);
                        Debug.Log($"[ARCameraProcessor] RawImage → {rt.sizeDelta} for {width}×{height}");
                    }
                }

                // YUV plane buffers
                m_YBuffer = new byte[image.GetPlane(0).data.Length];
                m_UBuffer = new byte[image.GetPlane(1).data.Length];
                m_VBuffer = new byte[image.GetPlane(2).data.Length];

                // Let each detector allocate its own resources
                /* <summary>Snippet: initialize detector modules only after frame dimensions are known.</summary> */
                foreach (var d in m_Detectors)
                    d.Initialize(width, height);

                m_Initialized = true;
            }

            // ------------------------------------------------------------------
            // YUV → RGB
            // ------------------------------------------------------------------
            /* <summary>Snippet: copy Y/U/V planes into a contiguous I420 Mat before color conversion.</summary> */
            image.GetPlane(0).data.CopyTo(m_YBuffer);
            image.GetPlane(1).data.CopyTo(m_UBuffer);
            image.GetPlane(2).data.CopyTo(m_VBuffer);

            m_YUV420Mat.put(0,                   0, m_YBuffer);
            m_YUV420Mat.put(height,              0, m_UBuffer);
            m_YUV420Mat.put(height + height / 4, 0, m_VBuffer);

            /* <summary>Snippet: convert CPU image from YUV I420 to upright RGB for detector consumption.</summary> */
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);
            Core.flip(m_RGBMat, m_RGBMat, 0); // correct upside-down feed

            // ------------------------------------------------------------------
            // Run detectors on the configured interval
            // ------------------------------------------------------------------
            /* <summary>Snippet: throttle detector execution to the configured detection FPS interval.</summary> */
            float interval = 1f / Mathf.Max(m_DetectionFPS, 0.1f);
            if (Time.time - m_LastDetectionTime >= interval)
            {
                foreach (var d in m_Detectors)
                    d.ProcessFrame(m_RGBMat);

                m_LastDetectionTime = Time.time;
            }

            // ------------------------------------------------------------------
            // Upload to GPU
            // ------------------------------------------------------------------
            /* <summary>Snippet: upload the annotated RGB Mat to the preview texture each frame.</summary> */
            OpenCVMatUtils.MatToTexture2D(m_RGBMat, m_OutputTexture);
        }
    }
}
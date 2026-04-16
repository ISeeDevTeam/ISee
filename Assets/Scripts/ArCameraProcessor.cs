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

        [Header("Saving")]
        [Tooltip("Interval in seconds to save the frame to local storage.")]
        [SerializeField] private float m_SaveInterval = 5f;

        [Tooltip("Optional Google Drive uploader to forward saved screenshots to.")]
        [SerializeField] private GoogleDriveUploader m_GoogleDriveUploader;

        // -------------------------------------------------------------------------
        // Private state
        // -------------------------------------------------------------------------
        private Texture2D m_OutputTexture;

        private Mat m_YUV420Mat;
        private Mat m_RGBMat;
        private Mat m_ResizedRGBMat;

        private byte[] m_YBuffer;
        private byte[] m_UBuffer;
        private byte[] m_VBuffer;

        private bool m_Initialized;
        private float m_LastDetectionTime;
        private float m_LastSaveTime;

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
            m_ResizedRGBMat?.Dispose();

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
                m_ResizedRGBMat = new Mat(360, 640, CvType.CV_8UC3);

                m_OutputTexture = new Texture2D(640, 360, TextureFormat.RGB24, false);

                if (m_OutputImage != null)
                {
                    m_OutputImage.texture = m_OutputTexture;
                    m_OutputImage.uvRect  = new Rect(0f, 0f, 1f, 1f);

                    // Resize the RawImage to 640x360 to prevent breaking UI elements
                    var rt = m_OutputImage.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.sizeDelta = new Vector2(640, 360);
                        Debug.LogWarning($"[ARCameraProcessor] RawImage → 640x360 for {width}×{height}");
                    }
                }

                // YUV plane buffers
                m_YBuffer = new byte[image.GetPlane(0).data.Length];
                m_UBuffer = new byte[image.GetPlane(1).data.Length];
                m_VBuffer = new byte[image.GetPlane(2).data.Length];

                // Let each detector allocate its own resources
                /* <summary>Snippet: initialize detector modules only after frame dimensions are known.</summary> */
                foreach (var d in m_Detectors)
                    d.Initialize(640, 360);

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
            
            // Resize actual processing matrix to match 640x360 output mapping limits!
            Imgproc.resize(m_RGBMat, m_ResizedRGBMat, new Size(640, 360));

            // ------------------------------------------------------------------
            // Run detectors on the configured interval
            // ------------------------------------------------------------------
            /* <summary>Snippet: throttle detector execution to the configured detection FPS interval.</summary> */
            bool anyDetection = false;
            float interval = 1f / Mathf.Max(m_DetectionFPS, 0.1f);
            if (Time.time - m_LastDetectionTime >= interval)
            {
                foreach (var d in m_Detectors)
                {
                    if (d.ProcessFrame(m_ResizedRGBMat))
                    {
                        anyDetection = true;
                    }
                }

                m_LastDetectionTime = Time.time;
            }

            // ------------------------------------------------------------------
            // Upload to GPU
            // ------------------------------------------------------------------
            /* <summary>Snippet: upload the annotated RGB Mat to the preview texture each frame.</summary> */
            OpenCVMatUtils.MatToTexture2D(m_ResizedRGBMat, m_OutputTexture);

            if (anyDetection && Time.time - m_LastSaveTime >= m_SaveInterval)
            {
                m_LastSaveTime = Time.time;
                
                string directoryPath = System.IO.Path.Combine(Application.persistentDataPath, "saved_images");
                if (!System.IO.Directory.Exists(directoryPath))
                {
                    System.IO.Directory.CreateDirectory(directoryPath);
                }

                string filename = "frame_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
                string filepath = System.IO.Path.Combine(directoryPath, filename);
                System.IO.File.WriteAllBytes(filepath, m_OutputTexture.EncodeToJPG());
                Debug.LogWarning($"[ARCameraProcessor] Saved frame to {filepath}");

                if (m_GoogleDriveUploader != null)
                {
                    m_GoogleDriveUploader.UploadImage(filepath);
                }
            }
        }
    }
}
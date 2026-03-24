using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

using System.IO;
using Rect = UnityEngine.Rect;

namespace Unity.XR.XREAL.Samples
{
    public class CarDetection : MonoBehaviour
    {
        [Header("AR Foundation")]
        [SerializeField] private ARCameraManager m_CameraManager;

        [Header("Output")]
        [SerializeField] private RawImage m_OutputImage;

        [Header("Haar Cascade (StreamingAssets)")]
        public string cascadeFile = "cars.xml";

        // New: assign this in the inspector (or via code) so face detections can trigger the popup
        [Header("Notifications")]
        [Tooltip("Optional PopupController to show notifications when cars are detected.")]
        public PopupController popupController;
        [Tooltip("Message shown when a car is first detected.")]
        public string carDetectedMessage = "Car detected";

        // ------------------------------
        // Mats & textures
        // ------------------------------
        private Texture2D m_OutputTexture;
        private Mat m_YUV420Mat;
        private Mat m_RGBMat;
        private Mat m_GrayMat;
        private MatOfRect m_Cars;

        // ------------------------------
        // Haar cascade
        // ------------------------------
        private CascadeClassifier m_CarCascade;
        private bool m_ModelReady = false;

        // ------------------------------
        // Buffers
        // ------------------------------
        private byte[] m_YBuffer;
        private byte[] m_UBuffer;
        private byte[] m_VBuffer;

        // ------------------------------
        // Initialization
        // ------------------------------
        private bool m_Initialized = false;

        // ------------------------------
        // Detection throttling
        // ------------------------------
        private float m_LastDetectionTime = 0f;
        private const float DETECTION_INTERVAL = 0.1f; // 10 FPS detection

        // ------------------------------
        // Detection state
        // ------------------------------
        private bool m_WasCarPresent = false;

        void OnEnable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived += OnCameraFrameReceived;

            InitializeCascade();
        }

        void OnDisable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived -= OnCameraFrameReceived;

            m_YUV420Mat?.Dispose();
            m_RGBMat?.Dispose();
            m_GrayMat?.Dispose();
            m_Cars?.Dispose();
            m_CarCascade?.Dispose();

            if (m_OutputTexture != null)
            {
                Destroy(m_OutputTexture);
                m_OutputTexture = null;
            }

            m_Initialized = false;
            m_ModelReady = false;
        }

        void InitializeCascade()
        {
            string cascadePath = Path.Combine(Application.streamingAssetsPath, cascadeFile);

#if UNITY_ANDROID && !UNITY_EDITOR
            string cascadeDest = Path.Combine(Application.persistentDataPath, cascadeFile);

            if (!File.Exists(cascadeDest))
                File.WriteAllBytes(cascadeDest, ReadStreamingAsset(cascadePath));

            cascadePath = cascadeDest;
#endif

            if (!File.Exists(cascadePath))
            {
                Debug.LogError("Car cascade file not found: " + cascadePath);
                return;
            }

            m_CarCascade = new CascadeClassifier(cascadePath);
            if (m_CarCascade == null || m_CarCascade.empty())
            {
                Debug.LogError("Failed to load Haar cascade: " + cascadePath);
                return;
            }

            m_ModelReady = true;
            Debug.Log("Car cascade loaded successfully: " + cascadePath);
        }

        // ------------------------------
        // Helper to read StreamingAssets on Android
        // ------------------------------
        private byte[] ReadStreamingAsset(string path)
        {
            using (var www = new UnityEngine.Networking.UnityWebRequest(path))
            {
                www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
                var asyncOp = www.SendWebRequest();
                while (!asyncOp.isDone) { }
                if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                    Debug.LogError("Failed to read asset: " + path);
                return www.downloadHandler.data;
            }
        }

        // ------------------------------
        // Camera frame
        // ------------------------------
        void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            if (!m_ModelReady)
                return;

            if (!m_CameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
                return;

            try
            {
                ProcessCameraImage(image);
            }
            finally
            {
                image.Dispose();
            }
        }

        void ProcessCameraImage(XRCpuImage image)
        {
            if (image.planeCount < 3)
                return;

            int width = image.width;
            int height = image.height;

            // ------------------------------
            // Initialize Mats and buffers once
            // ------------------------------
            if (!m_Initialized)
            {
                m_YUV420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat = new Mat(height, width, CvType.CV_8UC3);
                m_GrayMat = new Mat(height, width, CvType.CV_8UC1);
                m_Cars = new MatOfRect();

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                if (m_OutputImage != null)
                {
                    m_OutputImage.texture = m_OutputTexture;
                    m_OutputImage.uvRect = new Rect(0f, 0f, 1f, 1f);
                }

                var planeY = image.GetPlane(0);
                var planeU = image.GetPlane(1);
                var planeV = image.GetPlane(2);

                m_YBuffer = new byte[planeY.data.Length];
                m_UBuffer = new byte[planeU.data.Length];
                m_VBuffer = new byte[planeV.data.Length];

                m_Initialized = true;
            }

            // ------------------------------
            // Copy YUV planes
            // ------------------------------
            var yPlane = image.GetPlane(0);
            var uPlane = image.GetPlane(1);
            var vPlane = image.GetPlane(2);

            yPlane.data.CopyTo(m_YBuffer);
            uPlane.data.CopyTo(m_UBuffer);
            vPlane.data.CopyTo(m_VBuffer);

            m_YUV420Mat.put(0, 0, m_YBuffer);
            m_YUV420Mat.put(height, 0, m_UBuffer);
            m_YUV420Mat.put(height + height / 4, 0, m_VBuffer);

            // ------------------------------
            // Convert to RGB
            // ------------------------------
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);
            Core.flip(m_RGBMat, m_RGBMat, 0);

            // ------------------------------
            // Convert to grayscale for Haar cascade
            // ------------------------------
            Imgproc.cvtColor(m_RGBMat, m_GrayMat, Imgproc.COLOR_RGB2GRAY);
            Imgproc.equalizeHist(m_GrayMat, m_GrayMat);

            // ------------------------------
            // Detect car
            // ------------------------------
            if (Time.time - m_LastDetectionTime > DETECTION_INTERVAL)
            {
                m_CarCascade.detectMultiScale(
                    m_GrayMat,
                    m_Cars,
                    1.1,
                    2,
                    Objdetect.CASCADE_SCALE_IMAGE,
                    new Size(48, 48),
                    new Size());

                m_LastDetectionTime = Time.time;
            }

            OpenCVForUnity.CoreModule.Rect[] cars = m_Cars.toArray();
            bool hasCars = cars != null && cars.Length > 0;

            if (hasCars)
            {
                for (int i = 0; i < cars.Length; i++)
                {
                    OpenCVForUnity.CoreModule.Rect r = cars[i];
                    Imgproc.rectangle(
                        m_RGBMat,
                        new Point(r.x, r.y),
                        new Point(r.x + r.width, r.y + r.height),
                        new Scalar(0, 255, 0, 255),
                        3);
                }
            }

            if (hasCars && !m_WasCarPresent && popupController != null)
                popupController.Show(carDetectedMessage);

            m_WasCarPresent = hasCars;

            Utils.matToTexture2D(m_RGBMat, m_OutputTexture);

            if (m_OutputImage != null && m_OutputImage.texture != m_OutputTexture)
                m_OutputImage.texture = m_OutputTexture;
        }
        

    }
}
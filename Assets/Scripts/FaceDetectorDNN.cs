using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.DnnModule;
using OpenCVForUnity.UnityUtils;

using System.Collections.Generic;
using System.IO;
using Rect = UnityEngine.Rect;

namespace Unity.XR.XREAL.Samples
{
    public class ARFoundationFaceDetectionDNN : MonoBehaviour
    {
        [Header("AR Foundation")]
        [SerializeField] private ARCameraManager m_CameraManager;

        [Header("Output")]
        [SerializeField] private RawImage m_OutputImage;

        [Header("DNN Model Files (StreamingAssets)")]
        public string protoFile = "deploy.prototxt";
        public string modelFile = "res10_300x300_ssd_iter_140000_fp16.caffemodel";

        // ------------------------------
        // Mats & textures
        // ------------------------------
        private Texture2D m_OutputTexture;
        private Mat m_YUV420Mat;
        private Mat m_RGBMat;
        private Mat m_ResizedMat;

        // ------------------------------
        // DNN
        // ------------------------------
        private Net m_FaceNet;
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
        // Face struct
        // ------------------------------
        public struct DetectedFace
        {
            public float confidence;
            public Rect rect;
            public DetectedFace(float confidence, Rect rect)
            {
                this.confidence = confidence;
                this.rect = rect;
            }
        }

        void OnEnable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived += OnCameraFrameReceived;

            InitializeDNN();
        }

        void OnDisable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived -= OnCameraFrameReceived;

            m_YUV420Mat?.Dispose();
            m_RGBMat?.Dispose();
            m_ResizedMat?.Dispose();
            m_FaceNet?.Dispose();
        }

        void InitializeDNN()
        {
            // Android StreamingAssets workaround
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

            m_FaceNet = Dnn.readNetFromCaffe(protoPath, modelPath);
            if (m_FaceNet == null || m_FaceNet.empty())
            {
                Debug.LogError("Failed to load DNN face detector!");
                return;
            }

            // Optional backend
            m_FaceNet.setPreferableBackend(Dnn.DNN_BACKEND_OPENCV);
            m_FaceNet.setPreferableTarget(Dnn.DNN_TARGET_CPU);

            m_ModelReady = true;
            Debug.Log("DNN model loaded successfully");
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

            ProcessCameraImage(image);
            image.Dispose();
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
                m_ResizedMat = new Mat(300, 300, CvType.CV_8UC3);

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                m_OutputImage.texture = m_OutputTexture;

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
            // Resize for DNN
            // ------------------------------
            Imgproc.resize(m_RGBMat, m_ResizedMat, new Size(300, 300));

            // ------------------------------
            // Detect faces every DETECTION_INTERVAL
            // ------------------------------
            List<DetectedFace> faces = new List<DetectedFace>();
            if (Time.time - m_LastDetectionTime > DETECTION_INTERVAL)
            {
                faces = RunDetection(m_ResizedMat, width, height);
                m_LastDetectionTime = Time.time;
            }

            // ------------------------------
            // Draw
            // ------------------------------
            DrawFaces(m_RGBMat, faces);
            Utils.matToTexture2D(m_RGBMat, m_OutputTexture);
        }

        // ------------------------------
        // Run DNN detection
        // ------------------------------
        List<DetectedFace> RunDetection(Mat resized, int originalWidth, int originalHeight)
        {
            List<DetectedFace> faces = new List<DetectedFace>();

            Mat blob = Dnn.blobFromImage(resized, 1.0, new Size(300, 300), new Scalar(104, 177, 123), false, false);

            m_FaceNet.setInput(blob);
            Mat detections = m_FaceNet.forward();

            int count = detections.size(2);
            float[] data = new float[7]; // reuse

            for (int i = 0; i < count; i++)
            {
                detections.get(new int[] { 0, 0, i, 0 }, data);
                float confidence = data[2];
                if (confidence < 0.6f)
                    continue;

                float x1 = data[3] * originalWidth;
                float y1 = data[4] * originalHeight;
                float x2 = data[5] * originalWidth;
                float y2 = data[6] * originalHeight;

                faces.Add(new DetectedFace(confidence, new Rect(x1, y1, x2 - x1, y2 - y1)));
            }

            blob.Dispose();
            detections.Dispose();

            return faces;
        }

        // ------------------------------
        // Draw rectangles
        // ------------------------------
        void DrawFaces(Mat rgb, List<DetectedFace> faces)
        {
            foreach (var face in faces)
            {
                Imgproc.rectangle(rgb, new Point(face.rect.x, face.rect.y),
                                         new Point(face.rect.x + face.rect.width, face.rect.y + face.rect.height),
                                         new Scalar(0, 255, 0), 3);
            }
        }
    }
}
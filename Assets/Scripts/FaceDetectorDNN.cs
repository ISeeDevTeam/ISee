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
using OpenCVForUnity.UnityIntegration;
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

        [Header("Notifications")]
        [Tooltip("Optional PopupController to show notifications when faces are detected.")]
        public PopupController popupController;
        [Tooltip("Message shown when a face is first detected.")]
        public string faceDetectedMessage = "Face detected";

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

        private List<DetectedFace> m_LastFaces = new List<DetectedFace>();
        private bool m_WasFacePresent = false;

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

            m_FaceNet.setPreferableBackend(Dnn.DNN_BACKEND_OPENCV);
            m_FaceNet.setPreferableTarget(Dnn.DNN_TARGET_CPU);

            m_ModelReady = true;
            Debug.Log("DNN model loaded successfully");
        }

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
            // Initialize Mats, buffers, and texture once
            // ------------------------------
            if (!m_Initialized)
            {
                m_YUV420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat    = new Mat(height, width, CvType.CV_8UC3);
                m_ResizedMat = new Mat(300, 300, CvType.CV_8UC3);

                // Create texture at the EXACT camera resolution — no stretching
                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                m_OutputImage.texture = m_OutputTexture;

                // Reset UV rect to default (no flip via UV — we flip the Mat instead)
                m_OutputImage.uvRect = new Rect(0f, 0f, 1f, 1f);

                // ---------------------------------------------------------------
                // FIX: Resize the RawImage RectTransform to match the camera
                // image aspect ratio so the texture is never stretched.
                // We preserve the RawImage's current height and scale the width
                // to match the native aspect ratio.
                // ---------------------------------------------------------------
                RectTransform rt = m_OutputImage.GetComponent<RectTransform>();
                if (rt != null)
                {
                    float currentHeight = rt.sizeDelta.y;

                    // If the RectTransform height is 0 (e.g. stretch anchors), fall
                    // back to the rect's evaluated height in the canvas.
                    if (Mathf.Approximately(currentHeight, 0f))
                        currentHeight = rt.rect.height;

                    // Still zero? Default to a sensible display height.
                    if (Mathf.Approximately(currentHeight, 0f))
                        currentHeight = 720f;

                    float aspect = (float)width / (float)height;
                    rt.sizeDelta = new Vector2(currentHeight * aspect, currentHeight);

                    Debug.Log($"[FaceDetection] RawImage resized to {rt.sizeDelta} for camera {width}x{height}");
                }

                // Allocate YUV plane buffers
                var planeY = image.GetPlane(0);
                var planeU = image.GetPlane(1);
                var planeV = image.GetPlane(2);

                m_YBuffer = new byte[planeY.data.Length];
                m_UBuffer = new byte[planeU.data.Length];
                m_VBuffer = new byte[planeV.data.Length];

                m_Initialized = true;
            }

            // ------------------------------
            // Copy YUV planes into flat buffers
            // ------------------------------
            var yPlane = image.GetPlane(0);
            var uPlane = image.GetPlane(1);
            var vPlane = image.GetPlane(2);

            yPlane.data.CopyTo(m_YBuffer);
            uPlane.data.CopyTo(m_UBuffer);
            vPlane.data.CopyTo(m_VBuffer);

            // Place Y, then U, then V into the YUV420 Mat (I420 / planar layout)
            m_YUV420Mat.put(0,               0, m_YBuffer);
            m_YUV420Mat.put(height,          0, m_UBuffer);
            m_YUV420Mat.put(height + height / 4, 0, m_VBuffer);

            // ------------------------------
            // YUV → RGB, then flip vertically so the image is upright
            // ------------------------------
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);
            // Flip vertically (flip code 0) to correct the upside-down camera feed.
            // We do this on the Mat rather than via uvRect so bounding-box coordinates
            // remain consistent with the displayed image.
            Core.flip(m_RGBMat, m_RGBMat, 0);

            // ------------------------------
            // Resize for DNN input (300×300)
            // ------------------------------
            Imgproc.resize(m_RGBMat, m_ResizedMat, new Size(300, 300));

            // ------------------------------
            // Run detection at the configured interval
            // ------------------------------
            List<DetectedFace> faces;
            if (Time.time - m_LastDetectionTime > DETECTION_INTERVAL)
            {
                faces = RunDetection(m_ResizedMat, width, height);
                m_LastFaces = faces;
                m_LastDetectionTime = Time.time;

                if (popupController != null)
                {
                    if (faces.Count > 0 && !m_WasFacePresent)
                    {
                        popupController.ShowIfNotVisible(
                            string.IsNullOrEmpty(faceDetectedMessage) ? null : faceDetectedMessage);
                        m_WasFacePresent = true;
                    }
                    else if (faces.Count == 0)
                    {
                        m_WasFacePresent = false;
                    }
                }
            }
            else
            {
                faces = (m_LastFaces != null) ? m_LastFaces : new List<DetectedFace>();
            }

            // ------------------------------
            // Draw bounding boxes on the full-res RGB Mat
            // ------------------------------
            DrawFaces(m_RGBMat, faces);

            // Upload Mat → GPU texture
            OpenCVMatUtils.MatToTexture2D(m_RGBMat, m_OutputTexture);
        }

        // ------------------------------
        // Run DNN detection
        // DNN outputs are normalized [0..1] relative to the 300×300 input.
        // We scale them directly to the original camera frame dimensions.
        // ------------------------------
        List<DetectedFace> RunDetection(Mat resized, int originalWidth, int originalHeight)
        {
            List<DetectedFace> faces = new List<DetectedFace>();

            // Mean subtraction values for the SSD face detector
            Mat blob = Dnn.blobFromImage(resized, 1.0, new Size(300, 300),
                                          new Scalar(104, 177, 123), false, false);

            m_FaceNet.setInput(blob);
            Mat detections = m_FaceNet.forward();

            int count = detections.size(2);
            float[] data = new float[7];

            for (int i = 0; i < count; i++)
            {
                detections.get(new int[] { 0, 0, i, 0 }, data);
                float confidence = data[2];
                if (confidence < 0.5f)
                    continue;

                // data[3..6] are normalized coords → scale to original frame size
                float x1 = data[3] * originalWidth;
                float y1 = data[4] * originalHeight;
                float x2 = data[5] * originalWidth;
                float y2 = data[6] * originalHeight;

                // Clamp to frame bounds to avoid drawing outside the Mat
                x1 = Mathf.Clamp(x1, 0f, originalWidth  - 1);
                y1 = Mathf.Clamp(y1, 0f, originalHeight - 1);
                x2 = Mathf.Clamp(x2, 0f, originalWidth  - 1);
                y2 = Mathf.Clamp(y2, 0f, originalHeight - 1);

                float w = x2 - x1;
                float h = y2 - y1;

                if (w <= 0 || h <= 0)
                    continue;

                faces.Add(new DetectedFace(confidence, new Rect(x1, y1, w, h)));
            }

            blob.Dispose();
            detections.Dispose();

            return faces;
        }

        // ------------------------------
        // Draw bounding boxes + labels
        // ------------------------------
        void DrawFaces(Mat rgb, List<DetectedFace> faces)
        {
            int    fontFace  = Imgproc.FONT_HERSHEY_SIMPLEX;
            double fontScale = 0.6;
            int    thickness = 2;
            int    padding   = 6;

            foreach (var face in faces)
            {
                Point tl = new Point(face.rect.x, face.rect.y);
                Point br = new Point(face.rect.x + face.rect.width,
                                     face.rect.y + face.rect.height);

                // Green bounding box
                Imgproc.rectangle(rgb, tl, br, new Scalar(0, 255, 0), 3);

                // Label
                string label = string.Format("Person {0:F1}%", face.confidence * 100f);

                int[]  baseLineArr = new int[1];
                Size   textSize    = Imgproc.getTextSize(label, fontFace, fontScale,
                                                         thickness, baseLineArr);
                int baseLine = baseLineArr[0];

                // Try to place label above the box; fall back to below if out of bounds
                double bgX = face.rect.x;
                double bgY = face.rect.y - textSize.height - baseLine - padding;
                if (bgY < 0)
                    bgY = face.rect.y + face.rect.height + padding;

                Point bgTl = new Point(bgX, bgY);
                Point bgBr = new Point(bgX + textSize.width + padding * 2,
                                        bgY + textSize.height + baseLine + padding);

                // Clamp label background rect to image bounds
                bgTl.x = Mathf.Clamp((float)bgTl.x, 0f, rgb.cols() - 1);
                bgTl.y = Mathf.Clamp((float)bgTl.y, 0f, rgb.rows() - 1);
                bgBr.x = Mathf.Clamp((float)bgBr.x, 0f, rgb.cols() - 1);
                bgBr.y = Mathf.Clamp((float)bgBr.y, 0f, rgb.rows() - 1);

                // Filled dark background for readability
                Imgproc.rectangle(rgb, bgTl, bgBr, new Scalar(0, 0, 0), -1);

                // Text origin is bottom-left of the text block
                Point textOrg = new Point(bgTl.x + padding,
                                           bgBr.y - baseLine - (double)padding / 2);
                Imgproc.putText(rgb, label, textOrg, fontFace, fontScale,
                                new Scalar(0, 255, 0), thickness);
            }
        }
    }
}
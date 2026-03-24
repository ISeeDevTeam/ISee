using UnityEngine;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.DnnModule;
using System.Collections.Generic;
using System.IO;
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

        // -------------------------------------------------------------------------
        // Private state
        // -------------------------------------------------------------------------
        private Net  m_Net;
        private Mat  m_ResizedMat;   // 300×300 scratch buffer for DNN input

        private int  m_OriginalWidth;
        private int  m_OriginalHeight;

        private List<DetectedFace> m_LastFaces = new List<DetectedFace>();
        private bool               m_WasPresent;

        // -------------------------------------------------------------------------
        // Public face struct (useful if other systems want to query results)
        // -------------------------------------------------------------------------
        public struct DetectedFace
        {
            public float confidence;
            public Rect  rect;
            public DetectedFace(float confidence, Rect rect)
            {
                this.confidence = confidence;
                this.rect       = rect;
            }
        }

        // -------------------------------------------------------------------------
        // IDetector
        // -------------------------------------------------------------------------
        public void Initialize(int width, int height)
        {
            m_OriginalWidth  = width;
            m_OriginalHeight = height;
            m_ResizedMat     = new Mat(300, 300, CvType.CV_8UC3);

            LoadModel();
        }

        public void ProcessFrame(Mat rgbMat)
        {
            if (m_Net == null || m_Net.empty())
                return;

            Imgproc.resize(rgbMat, m_ResizedMat, new Size(300, 300));

            m_LastFaces = RunDetection(m_ResizedMat);

            DrawFaces(rgbMat, m_LastFaces);

            if (popupController != null)
            {
                if (m_LastFaces.Count > 0 && !m_WasPresent)
                    popupController.ShowIfNotVisible(
                        string.IsNullOrEmpty(detectedMessage) ? null : detectedMessage);
            }

            m_WasPresent = m_LastFaces.Count > 0;
        }

        public void Dispose()
        {
            m_ResizedMat?.Dispose();
            m_Net?.Dispose();
        }

        // -------------------------------------------------------------------------
        // Detection
        // -------------------------------------------------------------------------
        private List<DetectedFace> RunDetection(Mat resized300)
        {
            var faces = new List<DetectedFace>();

            Mat blob = Dnn.blobFromImage(resized300, 1.0,
                new Size(300, 300), new Scalar(104, 177, 123), false, false);

            m_Net.setInput(blob);
            Mat detections = m_Net.forward();

            int count = detections.size(2);
            float[] row = new float[7];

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

            blob.Dispose();
            detections.Dispose();

            return faces;
        }

        // -------------------------------------------------------------------------
        // Drawing
        // -------------------------------------------------------------------------
        private void DrawFaces(Mat rgb, List<DetectedFace> faces)
        {
            const int    fontFace  = Imgproc.FONT_HERSHEY_SIMPLEX;
            const double fontScale = 0.6;
            const int    thickness = 2;
            const int    padding   = 6;

            foreach (var face in faces)
            {
                // Bounding box
                Imgproc.rectangle(rgb,
                    new Point(face.rect.x, face.rect.y),
                    new Point(face.rect.x + face.rect.width, face.rect.y + face.rect.height),
                    new Scalar(0, 255, 0), 3); // green

                // Label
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

                Imgproc.rectangle(rgb, bgTl, bgBr, new Scalar(0, 0, 0), -1);
                Imgproc.putText(rgb, label,
                    new Point(bgTl.x + padding, bgBr.y - baseLine - padding / 2d),
                    fontFace, fontScale, new Scalar(0, 255, 0), thickness); // green
            }
        }

        // -------------------------------------------------------------------------
        // Model loading (handles Android StreamingAssets)
        // -------------------------------------------------------------------------
        private void LoadModel()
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

        private static byte[] ReadStreamingAsset(string path)
        {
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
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
    public class ARFoundationObjectDetectionDNN : MonoBehaviour
    {
        // ------------------------------
        // COCO class labels (80 classes)
        // SSD MobileNet was trained on COCO dataset
        // ------------------------------
        private static readonly string[] COCO_LABELS = new string[]
        {
            "background",
            "person", "bicycle", "car", "motorcycle", "airplane", "bus", "train", "truck", "boat",
            "traffic light", "fire hydrant", "stop sign", "parking meter", "bench",
            "bird", "cat", "dog", "horse", "sheep", "cow", "elephant", "bear", "zebra", "giraffe",
            "backpack", "umbrella", "handbag", "tie", "suitcase",
            "frisbee", "skis", "snowboard", "sports ball", "kite", "baseball bat",
            "baseball glove", "skateboard", "surfboard", "tennis racket",
            "bottle", "wine glass", "cup", "fork", "knife", "spoon", "bowl",
            "banana", "apple", "sandwich", "orange", "broccoli", "carrot", "hot dog",
            "pizza", "donut", "cake",
            "chair", "couch", "potted plant", "bed", "dining table", "toilet",
            "tv", "laptop", "mouse", "remote", "keyboard", "cell phone",
            "microwave", "oven", "toaster", "sink", "refrigerator",
            "book", "clock", "vase", "scissors", "teddy bear", "hair drier", "toothbrush"
        };

        [Header("AR Foundation")]
        [SerializeField] private ARCameraManager m_CameraManager;

        [Header("Output")]
        [SerializeField] private RawImage m_OutputImage;

        [Header("DNN Model Files (StreamingAssets)")]
        public string protoFile = "ssd_mobilenet_v2_coco_2018_03_29.pbtxt";
        public string modelFile = "ssd_mobilenet_v2_coco_2018_03_29.pb";

        [Header("Detection Settings")]
        [Range(0.1f, 0.9f)]
        public float confidenceThreshold = 0.5f;

        [Range(0.0f, 1.0f)]
        public float nmsThreshold = 0.4f;       // Non-Maximum Suppression threshold

        public bool showLabels = true;
        public bool showConfidence = true;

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
        private Net m_ObjectNet;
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

        // Cache last detections so we still draw between inference frames
        private List<DetectedObject> m_CachedDetections = new List<DetectedObject>();

        // ------------------------------
        // Object struct
        // ------------------------------
        public struct DetectedObject
        {
            public float confidence;
            public int classId;
            public string label;
            public Rect rect;

            public DetectedObject(float confidence, int classId, string label, Rect rect)
            {
                this.confidence = confidence;
                this.classId = classId;
                this.label = label;
                this.rect = rect;
            }
        }

        // Per-class colours so each label gets a consistent colour
        private static readonly Scalar[] CLASS_COLORS = GenerateColors(COCO_LABELS.Length);

        // ------------------------------
        // Lifecycle
        // ------------------------------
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
            m_ObjectNet?.Dispose();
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

            // SSD MobileNet v2 from TensorFlow uses readNetFromTensorflow.
            // If you have a .caffemodel use readNetFromCaffe instead.
            m_ObjectNet = Dnn.readNetFromTensorflow(modelPath, protoPath);

            if (m_ObjectNet == null || m_ObjectNet.empty())
            {
                Debug.LogError("[ObjectDetection] Failed to load SSD MobileNet model. " +
                               "Make sure both the .pb and .pbtxt files are in StreamingAssets.");
                return;
            }

            m_ObjectNet.setPreferableBackend(Dnn.DNN_BACKEND_OPENCV);
            m_ObjectNet.setPreferableTarget(Dnn.DNN_TARGET_CPU);

            m_ModelReady = true;
            Debug.Log("[ObjectDetection] SSD MobileNet model loaded successfully.");
        }

        // ------------------------------
        // Android StreamingAssets helper
        // ------------------------------
        private byte[] ReadStreamingAsset(string path)
        {
            using (var www = new UnityEngine.Networking.UnityWebRequest(path))
            {
                www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
                var asyncOp = www.SendWebRequest();
                while (!asyncOp.isDone) { }

                if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                    Debug.LogError("[ObjectDetection] Failed to read asset: " + path);

                return www.downloadHandler.data;
            }
        }

        // ------------------------------
        // Camera frame callback
        // ------------------------------
        void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            if (!m_ModelReady) return;

            if (!m_CameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;

            ProcessCameraImage(image);
            image.Dispose();
        }

        void ProcessCameraImage(XRCpuImage image)
        {
            if (image.planeCount < 3) return;

            int width  = image.width;
            int height = image.height;

            // ------------------------------
            // One-time setup
            // ------------------------------
            if (!m_Initialized)
            {
                m_YUV420Mat     = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat        = new Mat(height, width, CvType.CV_8UC3);
                // SSD MobileNet expects 300×300 input
                m_ResizedMat    = new Mat(300, 300, CvType.CV_8UC3);

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                m_OutputImage.texture = m_OutputTexture;

                m_YBuffer = new byte[image.GetPlane(0).data.Length];
                m_UBuffer = new byte[image.GetPlane(1).data.Length];
                m_VBuffer = new byte[image.GetPlane(2).data.Length];

                m_Initialized = true;
            }

            // ------------------------------
            // Copy YUV planes into buffers
            // ------------------------------
            image.GetPlane(0).data.CopyTo(m_YBuffer);
            image.GetPlane(1).data.CopyTo(m_UBuffer);
            image.GetPlane(2).data.CopyTo(m_VBuffer);

            m_YUV420Mat.put(0,              0, m_YBuffer);
            m_YUV420Mat.put(height,         0, m_UBuffer);
            m_YUV420Mat.put(height + height / 4, 0, m_VBuffer);

            // ------------------------------
            // YUV → RGB, flip vertical
            // ------------------------------
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);
            Core.flip(m_RGBMat, m_RGBMat, 0);

            // ------------------------------
            // Resize to 300×300 for DNN
            // ------------------------------
            Imgproc.resize(m_RGBMat, m_ResizedMat, new Size(300, 300));

            // ------------------------------
            // Run detection on interval
            // ------------------------------
            if (Time.time - m_LastDetectionTime > DETECTION_INTERVAL)
            {
                m_CachedDetections = RunDetection(m_ResizedMat, width, height);
                m_LastDetectionTime = Time.time;
            }

            // ------------------------------
            // Draw & upload to GPU
            // ------------------------------
            DrawObjects(m_RGBMat, m_CachedDetections);
            Utils.matToTexture2D(m_RGBMat, m_OutputTexture);
        }

        // ------------------------------
        // Run DNN inference
        // ------------------------------
        List<DetectedObject> RunDetection(Mat resized, int originalWidth, int originalHeight)
        {
            var results = new List<DetectedObject>();

            // SSD MobileNet mean subtraction values: (127.5, 127.5, 127.5), scale 1/127.5
            Mat blob = Dnn.blobFromImage(
                resized,
                1.0 / 127.5,
                new Size(300, 300),
                new Scalar(127.5, 127.5, 127.5),
                swapRB: true,
                crop: false
            );

            m_ObjectNet.setInput(blob);
            // SSD MobileNet (TF) output layer name
            Mat detections = m_ObjectNet.forward("detection_out");

            // Output shape: [1, 1, N, 7]
            // Each row: [_, classId, confidence, x1, y1, x2, y2]  (coords normalised 0-1)
            int numDetections = detections.size(2);
            float[] row = new float[7];

            for (int i = 0; i < numDetections; i++)
            {
                detections.get(new int[] { 0, 0, i, 0 }, row);

                float confidence = row[2];
                if (confidence < confidenceThreshold) continue;

                int classId = (int)row[1];

                // Guard against out-of-range class ids
                string label = (classId >= 0 && classId < COCO_LABELS.Length)
                               ? COCO_LABELS[classId]
                               : "unknown";

                // De-normalise to original image size
                float x1 = row[3] * originalWidth;
                float y1 = row[4] * originalHeight;
                float x2 = row[5] * originalWidth;
                float y2 = row[6] * originalHeight;

                // Clamp to image bounds
                x1 = Mathf.Clamp(x1, 0, originalWidth);
                y1 = Mathf.Clamp(y1, 0, originalHeight);
                x2 = Mathf.Clamp(x2, 0, originalWidth);
                y2 = Mathf.Clamp(y2, 0, originalHeight);

                results.Add(new DetectedObject(
                    confidence,
                    classId,
                    label,
                    new Rect(x1, y1, x2 - x1, y2 - y1)
                ));
            }

            blob.Dispose();
            detections.Dispose();

            return results;
        }

        // ------------------------------
        // Draw bounding boxes + labels
        // ------------------------------
        void DrawObjects(Mat rgb, List<DetectedObject> objects)
        {
            foreach (var obj in objects)
            {
                Scalar color = CLASS_COLORS[obj.classId % CLASS_COLORS.Length];

                // Bounding box
                Imgproc.rectangle(
                    rgb,
                    new Point(obj.rect.x, obj.rect.y),
                    new Point(obj.rect.x + obj.rect.width, obj.rect.y + obj.rect.height),
                    color,
                    thickness: 2
                );

                if (showLabels)
                {
                    string text = showConfidence
                        ? $"{obj.label} {obj.confidence:P0}"
                        : obj.label;

                    // Background pill for legibility
                    int fontFace  = Imgproc.FONT_HERSHEY_SIMPLEX;
                    double fontScale = 0.5;
                    int thickness  = 1;

                    Size textSize = Imgproc.getTextSize(text, fontFace, fontScale, thickness, new int[1]);

                    double labelX = obj.rect.x;
                    double labelY = obj.rect.y - 6;
                    if (labelY < textSize.height) labelY = obj.rect.y + textSize.height + 4;

                    Imgproc.rectangle(
                        rgb,
                        new Point(labelX, labelY - textSize.height - 4),
                        new Point(labelX + textSize.width + 4, labelY + 2),
                        color,
                        thickness: Core.FILLED
                    );

                    Imgproc.putText(
                        rgb,
                        text,
                        new Point(labelX + 2, labelY),
                        fontFace,
                        fontScale,
                        new Scalar(255, 255, 255),
                        thickness
                    );
                }
            }
        }

        // ------------------------------
        // Generate distinct colours per class
        // ------------------------------
        private static Scalar[] GenerateColors(int count)
        {
            Scalar[] colors = new Scalar[count];
            for (int i = 0; i < count; i++)
            {
                float hue = (i * 137.508f) % 360f; // golden-angle spacing
                Color rgb = Color.HSVToRGB(hue / 360f, 0.85f, 0.95f);
                colors[i] = new Scalar(rgb.r * 255, rgb.g * 255, rgb.b * 255);
            }
            return colors;
        }
    }
}
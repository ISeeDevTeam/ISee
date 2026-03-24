// // =============================================================================
// //  YoloV8LicensePlateDetector.cs
// //  Unity 6.3  |  com.unity.ai.inference  (namespace: Unity.Sentis)  |  Target: Beam Pro / XREAL
// // =============================================================================
// //
// //  SETUP INSTRUCTIONS
// //  ------------------
// //  1. In Unity, open Window > Package Manager, install "AI Inference" (com.unity.ai.inference).
// //  2. Drag yolov8n.onnx into your Assets folder. Unity will import it as a ModelAsset.
// //  3. Attach this script to a GameObject in your scene.
// //  4. Assign the ModelAsset, a RawImage (for debug preview), and a Canvas/Text for labels.
// //  5. Build > Android, targeting Beam Pro device.
// //
// //  MODEL NOTES
// //  -----------
// //  The supplied yolov8n.onnx is a COCO-pretrained model (80 classes).
// //  COCO class 2  = "car"  (useful as a rough vehicle detector)
// //  COCO class 11 = "stop sign"
// //
// //  For TRUE license-plate detection you need a model fine-tuned on plate data.
// //  Popular options:
// //    - Roboflow "License Plate Recognition" dataset → train YOLOv8n, export ONNX
// //    - Swap the onnx file and update CLASSES[] / TARGET_CLASSES below.
// //
// //  For character/OCR after detection, see the RunOcrOnCrop() stub at the bottom.
// //
// //  INPUT  : "images"   float32  [1, 3, 640, 640]   normalised 0-1, RGB
// //  OUTPUT : "output0"  float32  [1, 84, 8400]       (4 box coords + 80 class scores)
// // =============================================================================
//
// using System;
// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.UI;
//          // com.unity.ai.inference — namespace is still Unity.Sentis
//
// public class YoloV8LicensePlateDetector : MonoBehaviour
// {
//     // ------------------------------------------------------------------
//     //  Inspector fields
//     // ------------------------------------------------------------------
//     [Header("Model")]
//     [Tooltip("Drag yolov8n.onnx (imported as ModelAsset) here.")]
//     public Unity.InferenceEngine.ModelAsset modelAsset;
//
//     [Header("Camera")]
//     [Tooltip("Leave null to use the first available camera (device camera on Beam Pro).")]
//     public WebCamTexture webCamTexture;
//     public int cameraWidth  = 1280;
//     public int cameraHeight = 720;
//     public int cameraFPS    = 30;
//
//     [Header("Detection")]
//     [Range(0.01f, 0.99f)]
//     public float confidenceThreshold = 0.40f;
//     [Range(0.01f, 0.99f)]
//     public float iouThreshold        = 0.45f;
//     [Tooltip("Run inference every N frames (lower = faster drain).")]
//     public int inferenceEveryNFrames = 3;
//
//     [Header("UI (optional)")]
//     [Tooltip("RawImage to show camera feed.")]
//     public RawImage previewImage;
//     [Tooltip("Parent GameObject (Panel) that bounding-box overlays are spawned under.")]
//     public GameObject boxContainer;
//     [Tooltip("Prefab with Image + Text child for bounding boxes (or leave null for gizmo-only mode).")]
//     public GameObject boxPrefab;
//
//     // ------------------------------------------------------------------
//     //  COCO class list — replace with your fine-tuned labels if needed
//     // ------------------------------------------------------------------
//     private static readonly string[] CLASSES = {
//         "person","bicycle","car","motorcycle","airplane","bus","train","truck","boat",
//         "traffic light","fire hydrant","stop sign","parking meter","bench","bird","cat",
//         "dog","horse","sheep","cow","elephant","bear","zebra","giraffe","backpack",
//         "umbrella","handbag","tie","suitcase","frisbee","skis","snowboard","sports ball",
//         "kite","baseball bat","baseball glove","skateboard","surfboard","tennis racket",
//         "bottle","wine glass","cup","fork","knife","spoon","bowl","banana","apple",
//         "sandwich","orange","broccoli","carrot","hot dog","pizza","donut","cake","chair",
//         "couch","potted plant","bed","dining table","toilet","tv","laptop","mouse",
//         "remote","keyboard","cell phone","microwave","oven","toaster","sink",
//         "refrigerator","book","clock","vase","scissors","teddy bear","hair drier",
//         "toothbrush"
//     };
//
//     // Which class indices to keep in output (filter for plates/vehicles).
//     // With a plate-specific model set this to {0} (your single "plate" class).
//     // With COCO, show car(2) + truck(7) + motorcycle(3) as a proxy until fine-tuned.
//     private static readonly HashSet<int> TARGET_CLASSES = new HashSet<int> { 2, 3, 7, 11 };
//
//     // ------------------------------------------------------------------
//     //  Private state
//     // ------------------------------------------------------------------
//     private Unity.InferenceEngine.Worker   _worker;
//     private Unity.InferenceEngine.Model    _runtimeModel;
//     private Texture2D _inputTex;
//
//     private const int INPUT_SIZE = 640;
//     private int  _frameCounter  = 0;
//     private bool _inferring      = false;
//
//     private readonly List<Detection> _lastDetections = new List<Detection>();
//     private readonly List<GameObject> _boxPool        = new List<GameObject>();
//
//     // ------------------------------------------------------------------
//     //  Detection helper struct
//     // ------------------------------------------------------------------
//     private struct Detection
//     {
//         public Rect  box;        // normalised [0,1] xywh relative to INPUT_SIZE
//         public int   classId;
//         public float confidence;
//     }
//
//     // ==================================================================
//     //  Unity lifecycle
//     // ==================================================================
//
//     private void Awake()
//     {
//         if (modelAsset == null)
//         {
//             Debug.LogError("[YOLOv8] modelAsset is not assigned! Drag yolov8n.onnx onto this component.");
//             enabled = false;
//             return;
//         }
//
//         // Load & compile model
//         _runtimeModel = Unity.InferenceEngine.ModelLoader.Load(modelAsset);
//         // GPUCompute = best on Android GPU; swap to BackendType.CPU if you hit errors
//         _worker = new Unity.InferenceEngine.Worker(_runtimeModel, Unity.InferenceEngine.BackendType.GPUCompute);
//
//         // Allocate CPU-side texture for preprocessing
//         _inputTex = new Texture2D(INPUT_SIZE, INPUT_SIZE, TextureFormat.RGB24, false);
//
//         Debug.Log("[YOLOv8] Model loaded. Inputs: " + _runtimeModel.inputs.Count
//                   + "  Outputs: " + _runtimeModel.outputs.Count);
//     }
//
//     private void Start()
//     {
//         StartCoroutine(InitCamera());
//     }
//
//     private IEnumerator InitCamera()
//     {
//         // Request camera permission on Android
//         yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
//         if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
//         {
//             Debug.LogError("[YOLOv8] Camera permission denied.");
//             yield break;
//         }
//
//         // Pick the best available camera (back-facing preferred for Beam Pro pass-through)
//         WebCamDevice[] devices = WebCamTexture.devices;
//         if (devices.Length == 0) { Debug.LogError("[YOLOv8] No cameras found."); yield break; }
//
//         string camName = devices[0].name;
//         foreach (var d in devices)
//         {
//             if (!d.isFrontFacing) { camName = d.name; break; }
//         }
//
//         if (webCamTexture == null)
//             webCamTexture = new WebCamTexture(camName, cameraWidth, cameraHeight, cameraFPS);
//
//         webCamTexture.Play();
//         if (previewImage != null) previewImage.texture = webCamTexture;
//
//         Debug.Log("[YOLOv8] Camera started: " + camName
//                   + "  " + webCamTexture.width + "x" + webCamTexture.height);
//     }
//
//     private void Update()
//     {
//         if (webCamTexture == null || !webCamTexture.isPlaying || _inferring) return;
//         if (!webCamTexture.didUpdateThisFrame) return;
//
//         _frameCounter++;
//         if (_frameCounter % inferenceEveryNFrames != 0) return;
//
//         StartCoroutine(RunInference());
//     }
//
//     private void OnDestroy()
//     {
//         _worker?.Dispose();
//         if (webCamTexture != null && webCamTexture.isPlaying) webCamTexture.Stop();
//         if (_inputTex != null) Destroy(_inputTex);
//     }
//
//     // ==================================================================
//     //  Inference pipeline
//     // ==================================================================
//
//     private IEnumerator RunInference()
//     {
//         _inferring = true;
//
//         // --- 1. Preprocess: resize camera frame → 640×640 RGB tensor ---
//         PreprocessCameraFrame();
//
//         // Build input tensor from texture [1, 3, 640, 640] NCHW float32, range 0-1
//         using var inputTensor = Unity.InferenceEngine.TextureConverter.ToTensor(_inputTex, INPUT_SIZE, INPUT_SIZE, 3);
//
//         // --- 2. Run model ---
//         _worker.Schedule(inputTensor);
//
//         // Yield one frame so the GPU can breathe (avoids GPU timeout on mobile)
//         yield return null;
//
//         // --- 3. Read output ---
//         using var outputTensor = _worker.PeekOutput("output0") as Unity.InferenceEngine.Tensor<float>;
//         if (outputTensor == null)
//         {
//             Debug.LogError("[YOLOv8] Could not read output tensor 'output0'.");
//             _inferring = false;
//             yield break;
//         }
//
//         // Download via index accessor — works across all Sentis versions
//         int rows = outputTensor.shape[1];   // 84
//         int cols = outputTensor.shape[2];   // 8400
//         float[] outputData = new float[rows * cols];
//         for (int i = 0; i < outputData.Length; i++)
//             outputData[i] = outputTensor[i];
//
//         // --- 4. Decode detections ---
//         _lastDetections.Clear();
//         DecodeOutput(outputData, rows, cols);
//
//         // --- 5. NMS ---
//         var nmsResults = NonMaxSuppression(_lastDetections, iouThreshold);
//
//         // --- 6. Update UI ---
//         DrawBoxes(nmsResults);
//
//         _inferring = false;
//     }
//
//     // ------------------------------------------------------------------
//     //  Preprocessing
//     // ------------------------------------------------------------------
//
//     private void PreprocessCameraFrame()
//     {
//         // Blit camera texture into a 640×640 RenderTexture, then read back
//         var rt = RenderTexture.GetTemporary(INPUT_SIZE, INPUT_SIZE, 0, RenderTextureFormat.ARGB32);
//         Graphics.Blit(webCamTexture, rt);
//
//         RenderTexture prev = RenderTexture.active;
//         RenderTexture.active = rt;
//         _inputTex.ReadPixels(new Rect(0, 0, INPUT_SIZE, INPUT_SIZE), 0, 0);
//         _inputTex.Apply();
//         RenderTexture.active = prev;
//         RenderTexture.ReleaseTemporary(rt);
//     }
//
//     // ------------------------------------------------------------------
//     //  Output decoding  (YOLOv8 format: [1, 84, 8400])
//     //  Layout: dim1 = [cx, cy, w, h, class0_score, ..., class79_score]
//     // ------------------------------------------------------------------
//
//     private void DecodeOutput(float[] data, int rows, int cols)
//     {
//         // rows = 84 (4 box + 80 classes), cols = 8400 anchors
//         // data is laid out [row0_col0, row0_col1, ..., row0_col8399, row1_col0, ...]
//         for (int col = 0; col < cols; col++)
//         {
//             // Box centre + size (normalised to INPUT_SIZE)
//             float cx = data[0 * cols + col];
//             float cy = data[1 * cols + col];
//             float bw = data[2 * cols + col];
//             float bh = data[3 * cols + col];
//
//             // Find best class score
//             float bestScore = 0f;
//             int   bestClass = -1;
//             for (int c = 0; c < CLASSES.Length; c++)
//             {
//                 float score = data[(4 + c) * cols + col];
//                 if (score > bestScore)
//                 {
//                     bestScore = score;
//                     bestClass = c;
//                 }
//             }
//
//             if (bestScore < confidenceThreshold) continue;
//             if (!TARGET_CLASSES.Contains(bestClass)) continue;
//
//             // Convert cx/cy/w/h (pixels in 640 space) to normalised xywh
//             float nx = (cx - bw * 0.5f) / INPUT_SIZE;
//             float ny = (cy - bh * 0.5f) / INPUT_SIZE;
//             float nw = bw / INPUT_SIZE;
//             float nh = bh / INPUT_SIZE;
//
//             _lastDetections.Add(new Detection
//             {
//                 box        = new Rect(nx, ny, nw, nh),
//                 classId    = bestClass,
//                 confidence = bestScore
//             });
//         }
//     }
//
//     // ------------------------------------------------------------------
//     //  Non-Maximum Suppression
//     // ------------------------------------------------------------------
//
//     private List<Detection> NonMaxSuppression(List<Detection> dets, float iouThresh)
//     {
//         // Sort by confidence descending
//         dets.Sort((a, b) => b.confidence.CompareTo(a.confidence));
//
//         var result = new List<Detection>();
//         var suppressed = new bool[dets.Count];
//
//         for (int i = 0; i < dets.Count; i++)
//         {
//             if (suppressed[i]) continue;
//             result.Add(dets[i]);
//             for (int j = i + 1; j < dets.Count; j++)
//             {
//                 if (suppressed[j]) continue;
//                 if (dets[i].classId != dets[j].classId) continue;
//                 if (ComputeIoU(dets[i].box, dets[j].box) > iouThresh)
//                     suppressed[j] = true;
//             }
//         }
//         return result;
//     }
//
//     private static float ComputeIoU(Rect a, Rect b)
//     {
//         float ix = Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
//         float iy = Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
//         float intersection = ix * iy;
//         float union = a.width * a.height + b.width * b.height - intersection;
//         return union <= 0f ? 0f : intersection / union;
//     }
//
//     // ==================================================================
//     //  UI: draw bounding boxes
//     // ==================================================================
//
//     private void DrawBoxes(List<Detection> detections)
//     {
//         // Return pooled boxes
//         foreach (var go in _boxPool) go.SetActive(false);
//
//         if (boxContainer == null || boxPrefab == null)
//         {
//             // Fallback: just log detections
//             foreach (var d in detections)
//                 Debug.Log($"[YOLOv8] {CLASSES[d.classId]}  conf={d.confidence:F2}"
//                         + $"  box=({d.box.x:F2},{d.box.y:F2},{d.box.width:F2},{d.box.height:F2})");
//             return;
//         }
//
//         Vector2 containerSize = boxContainer.GetComponent<RectTransform>().rect.size;
//
//         for (int i = 0; i < detections.Count; i++)
//         {
//             var det = detections[i];
//
//             // Obtain or create box GameObject
//             GameObject boxGO;
//             if (i < _boxPool.Count)
//             {
//                 boxGO = _boxPool[i];
//                 boxGO.SetActive(true);
//             }
//             else
//             {
//                 boxGO = Instantiate(boxPrefab, boxContainer.transform);
//                 _boxPool.Add(boxGO);
//             }
//
//             // Position & size the RectTransform
//             var rt = boxGO.GetComponent<RectTransform>();
//             if (rt != null)
//             {
//                 // YOLOv8 uses top-left origin; Unity UI origin is bottom-left
//                 float x = det.box.x * containerSize.x;
//                 float y = (1f - det.box.y - det.box.height) * containerSize.y;
//                 float w = det.box.width  * containerSize.x;
//                 float h = det.box.height * containerSize.y;
//
//                 rt.anchorMin = Vector2.zero;
//                 rt.anchorMax = Vector2.zero;
//                 rt.anchoredPosition = new Vector2(x, y);
//                 rt.sizeDelta = new Vector2(w, h);
//             }
//
//             // Label
//             var label = boxGO.GetComponentInChildren<Text>();
//             if (label != null)
//                 label.text = $"{CLASSES[det.classId]} {det.confidence:P0}";
//         }
//     }
//
//     // ==================================================================
//     //  OCR stub — plug in your text-recognition model here
//     // ==================================================================
//
//     /// <summary>
//     /// Crops the detected region from the camera frame and passes it to
//     /// an OCR model for character recognition.  Implement or swap in
//     /// a text-detection ONNX (e.g. a CRNN or PaddleOCR export) here.
//     /// </summary>
//     private void RunOcrOnCrop(Rect normBox)
//     {
//         // 1. Crop from webCamTexture using normBox
//         int px = Mathf.RoundToInt(normBox.x      * webCamTexture.width);
//         int py = Mathf.RoundToInt(normBox.y      * webCamTexture.height);
//         int pw = Mathf.RoundToInt(normBox.width  * webCamTexture.width);
//         int ph = Mathf.RoundToInt(normBox.height * webCamTexture.height);
//
//         // 2. ReadPixels → feed to your OCR worker → read string output
//         // TODO: load a second ONNX worker for OCR (same pattern as above)
//         Debug.Log($"[OCR] Crop region: x={px} y={py} w={pw} h={ph}  — implement OCR here.");
//     }
//
//     // ==================================================================
//     //  Gizmos: draw detections in Scene view for quick debugging
//     // ==================================================================
// #if UNITY_EDITOR
//     private void OnDrawGizmos()
//     {
//         if (_lastDetections == null) return;
//         Gizmos.color = Color.green;
//         foreach (var d in _lastDetections)
//             Gizmos.DrawWireCube(
//                 new Vector3(d.box.x + d.box.width  * 0.5f,
//                             d.box.y + d.box.height * 0.5f, 0),
//                 new Vector3(d.box.width, d.box.height, 0));
//     }
// #endif
// }
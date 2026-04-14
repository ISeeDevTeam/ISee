using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using UnityEngine;
using Rect = OpenCVForUnity.CoreModule.Rect;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Template-matching based stop-sign detector.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable stop-sign detection.
    /// </summary>
    public class StopSignDetector : MonoBehaviour, IDetector
    {
        [Header("Template")]
        [Tooltip("Prototype stop-sign image used for matching.")]
        [SerializeField] private Texture2D stopPrototypeTexture;

        [Header("Detection")]
        [Tooltip("Lower value = more precise but slower.")]
        [SerializeField] private int stepSize = 4;
        [Tooltip("Minimum accepted normalized cross-correlation confidence (0.0 to 1.0). Default ~0.55")]
        [SerializeField] private double similarityThreshold = 0.36;

        [Header("Notifications")]
        [Tooltip("Optional PopupController to show a message on first detection.")]
        [SerializeField] private PopupController popupController;
        [SerializeField] private string detectedMessage = "Stop sign detected";

        private Mat m_PrototypeMat;
        private bool m_WasPresent;

        public void Initialize(int width, int height)
        {
            /* <summary>Snippet: validate prototype assignment before allocating detector state.</summary> */
            if (stopPrototypeTexture == null)
            {
                Debug.LogWarning("[StopSignDetector] No prototype texture assigned.");
                return;
            }

            /* <summary>Snippet: rebuild prototype Mat from the configured Texture2D asset.</summary> */
            m_PrototypeMat?.Dispose();
            m_PrototypeMat = new Mat(stopPrototypeTexture.height, stopPrototypeTexture.width, CvType.CV_8UC3);
            
            try 
            {
                Utils.texture2DToMat(stopPrototypeTexture, m_PrototypeMat);
            }
            catch (System.Exception)
            {
                // Fallback for asset inspector setting "Read/Write" disabled
                RenderTexture tmp = RenderTexture.GetTemporary(stopPrototypeTexture.width, stopPrototypeTexture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(stopPrototypeTexture, tmp);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = tmp;
                Texture2D readableText = new Texture2D(stopPrototypeTexture.width, stopPrototypeTexture.height, TextureFormat.RGBA32, false);
                readableText.ReadPixels(new UnityEngine.Rect(0, 0, tmp.width, tmp.height), 0, 0);
                readableText.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(tmp);
                
                Utils.texture2DToMat(readableText, m_PrototypeMat);
                Destroy(readableText);
            }
        }

        public void ProcessFrame(Mat rgbMat)
        {
            /* <summary>Snippet: skip frame processing until a valid prototype matrix exists.</summary> */
            if (m_PrototypeMat == null || m_PrototypeMat.empty())
                return;

            /* <summary>Snippet: perform multi-scale template search and threshold the best candidate.</summary> */
            Rect bestMatch = FindBestMatch(rgbMat, m_PrototypeMat, out double bestSimilarity);
            bool hasDetection = bestMatch.width > 0 && bestMatch.height > 0 && bestSimilarity >= similarityThreshold;

            if (Time.frameCount % 30 == 0)
            {
                Debug.LogWarning($"[StopSignDetector] Peak Confidence: {bestSimilarity:F3} | Required Threshold: {similarityThreshold}");
            }

            /* <summary>Snippet: draw the winning template match rectangle on the camera frame.</summary> */
            if (hasDetection)
            {
                Scalar boxColor = new Scalar(255, 0, 255); // magenta
                int thickness = 3;
                
                Imgproc.rectangle(rgbMat,
                    new Point(bestMatch.x, bestMatch.y),
                    new Point(bestMatch.x + bestMatch.width, bestMatch.y + bestMatch.height),
                    boxColor, thickness);

                // Draw label pill above the bounding box
                string labelText = "Stop Sign";
                int fontFace = Imgproc.FONT_HERSHEY_SIMPLEX;
                double fontScale = 0.4;
                int textThickness = 1;
                int padding = 2;

                int[] baseline = new int[1] { 0 };
                Size textSize = Imgproc.getTextSize(labelText, fontFace, fontScale, textThickness, baseline);

                int bgX1 = bestMatch.x;
                int bgY1 = bestMatch.y - (int)textSize.height - padding * 2;
                int bgX2 = bestMatch.x + (int)textSize.width + padding * 2;
                int bgY2 = bestMatch.y;

                if (bgY1 < 0)
                {
                    bgY2 -= bgY1;
                    bgY1 = 0;
                }

                Imgproc.rectangle(rgbMat, new Point(bgX1, bgY1), new Point(bgX2, bgY2), boxColor, -1);
                Imgproc.putText(rgbMat, labelText, new Point(bgX1 + padding, bgY2 - padding), fontFace, fontScale, new Scalar(255, 255, 255, 255), textThickness);
            }

            /* <summary>Snippet: fire popup only on first-detection transitions to avoid repeated notifications.</summary> */
            if (popupController != null && hasDetection && !m_WasPresent)
                popupController.ShowIfNotVisible(string.IsNullOrEmpty(detectedMessage) ? null : detectedMessage);

            m_WasPresent = hasDetection;
        }

        public void Dispose()
        {
            /* <summary>Snippet: release prototype Mat and clear detector-owned references.</summary> */
            m_PrototypeMat?.Dispose();
            m_PrototypeMat = null;
        }

        /// <summary>
        /// Finds the best matching region of stopPrototype inside targetImage using
        /// sliding-window + image pyramid comparison (mean-square-error similarity).
        /// </summary>
        /// <param name="targetImage">The scene image to search within (as Texture2D).</param>
        /// <param name="stopPrototype">The prototype/template to search for (as Texture2D).</param>
        /// <returns>A Rect representing the best-match bounding box in targetImage.</returns>
        public Rect FindBestMatch(Texture2D targetImage, Texture2D stopPrototype)
        {
            /* <summary>Snippet: convert Texture2D inputs into OpenCV Mats before running matching logic.</summary> */
            Mat target = new Mat(targetImage.height, targetImage.width, CvType.CV_8UC3);
            Mat prototype = new Mat(stopPrototype.height, stopPrototype.width, CvType.CV_8UC3);

            Utils.texture2DToMat(targetImage, target);
            Utils.texture2DToMat(stopPrototype, prototype);

            /* <summary>Snippet: invoke Mat-based matcher and dispose temporary conversion buffers.</summary> */
            Rect result = FindBestMatch(target, prototype, out _);

            target.Dispose();
            prototype.Dispose();

            return result;
        }

        private Rect FindBestMatch(Mat targetImage, Mat stopPrototype, out double bestSimilarity)
        {
            /* <summary>Snippet: downscale large frames to cap sliding-window search cost.</summary> */
            int resizedWidth = Mathf.Min(500, targetImage.cols());
            int resizedHeight = Mathf.RoundToInt((float)resizedWidth * targetImage.rows() / targetImage.cols());

            Mat resizedTarget = new Mat();
            Imgproc.resize(targetImage, resizedTarget, new Size(resizedWidth, resizedHeight));

            double scaleX = (double)targetImage.cols() / resizedWidth;
            double scaleY = (double)targetImage.rows() / resizedHeight;

            double maxSim = -1d;
            Rect maxBox = new Rect(0, 0, 0, 0);

            const float pyramidScale = 1.5f;
            const int minSize = 50;
            int maxSize = Mathf.Min(resizedTarget.rows(), resizedTarget.cols());

            Mat currentProto = new Mat();
            if (stopPrototype.channels() == 4)
                Imgproc.cvtColor(stopPrototype, currentProto, Imgproc.COLOR_RGBA2RGB);
            else if (stopPrototype.channels() == 1)
                Imgproc.cvtColor(stopPrototype, currentProto, Imgproc.COLOR_GRAY2RGB);
            else stopPrototype.copyTo(currentProto);

            Mat target3C = new Mat();
            if (resizedTarget.channels() == 4)
                Imgproc.cvtColor(resizedTarget, target3C, Imgproc.COLOR_RGBA2RGB);
            else if (resizedTarget.channels() == 1)
                Imgproc.cvtColor(resizedTarget, target3C, Imgproc.COLOR_GRAY2RGB);
            else resizedTarget.copyTo(target3C);

            /* <summary>Snippet: slide a pyramid-scaled prototype over the frame and keep highest similarity ROI.</summary> */
            while (true)
            {
                int protoH = currentProto.rows();
                int protoW = currentProto.cols();

                if (protoH >= minSize && protoW >= minSize && protoH <= maxSize && protoW <= maxSize)
                {
                    using Mat resultInfo = new Mat();
                    // Use Normalized Cross-Correlation (TM_CCOEFF_NORMED) to ignore lighting variations
                    Imgproc.matchTemplate(target3C, currentProto, resultInfo, Imgproc.TM_CCOEFF_NORMED);

                    Core.MinMaxLocResult mmr = Core.minMaxLoc(resultInfo);
                    // CCOEFF_NORMED returns confidence as maxVal (0.0 to 1.0)
                    double sim = mmr.maxVal;

                    if (sim > maxSim)
                    {
                        maxSim = sim;
                        maxBox = new Rect((int)mmr.maxLoc.x, (int)mmr.maxLoc.y, protoW, protoH);
                    }
                }

                int nextW = Mathf.RoundToInt(currentProto.cols() / pyramidScale);
                int nextH = Mathf.RoundToInt(currentProto.rows() / pyramidScale);
                if (nextW < minSize || nextH < minSize)
                    break;

                Mat resizedProto = new Mat();
                Imgproc.resize(currentProto, resizedProto, new Size(nextW, nextH));
                currentProto.Dispose();
                currentProto = resizedProto;
            }

            currentProto.Dispose();
            target3C.Dispose();
            resizedTarget.Dispose();

            /* <summary>Snippet: map best ROI coordinates from resized search space back to original frame.</summary> */
            bestSimilarity = maxSim;
            if (maxSim < 0)
                return new Rect(0, 0, 0, 0);

            int mappedX = Mathf.Clamp(Mathf.RoundToInt((float)(maxBox.x * scaleX)), 0, targetImage.cols() - 1);
            int mappedY = Mathf.Clamp(Mathf.RoundToInt((float)(maxBox.y * scaleY)), 0, targetImage.rows() - 1);
            int mappedW = Mathf.Clamp(Mathf.RoundToInt((float)(maxBox.width * scaleX)), 1, targetImage.cols() - mappedX);
            int mappedH = Mathf.Clamp(Mathf.RoundToInt((float)(maxBox.height * scaleY)), 1, targetImage.rows() - mappedY);

            return new Rect(mappedX, mappedY, mappedW, mappedH);
        }

    }
}
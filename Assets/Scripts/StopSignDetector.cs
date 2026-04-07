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
        [Tooltip("Minimum accepted inverse-MSE similarity. Increase to reduce false positives.")]
        [SerializeField] private double similarityThreshold = 0.05;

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
            Utils.texture2DToMat(stopPrototypeTexture, m_PrototypeMat);
        }

        public void ProcessFrame(Mat rgbMat)
        {
            /* <summary>Snippet: skip frame processing until a valid prototype matrix exists.</summary> */
            if (m_PrototypeMat == null || m_PrototypeMat.empty())
                return;

            /* <summary>Snippet: perform multi-scale template search and threshold the best candidate.</summary> */
            Rect bestMatch = FindBestMatch(rgbMat, m_PrototypeMat, out double bestSimilarity);
            bool hasDetection = bestMatch.width > 0 && bestMatch.height > 0 && bestSimilarity >= similarityThreshold;

            /* <summary>Snippet: draw the winning template match rectangle on the camera frame.</summary> */
            if (hasDetection)
            {
                Imgproc.rectangle(rgbMat,
                    new Point(bestMatch.x, bestMatch.y),
                    new Point(bestMatch.x + bestMatch.width, bestMatch.y + bestMatch.height),
                    new Scalar(255, 0, 255), 3);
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

            Mat currentProto = stopPrototype.clone();

            /* <summary>Snippet: slide a pyramid-scaled prototype over the frame and keep highest similarity ROI.</summary> */
            while (true)
            {
                int protoH = currentProto.rows();
                int protoW = currentProto.cols();

                if (protoH >= minSize && protoW >= minSize && protoH <= maxSize && protoW <= maxSize)
                {
                    for (int y = 0; y <= resizedTarget.rows() - protoH; y += Mathf.Max(1, stepSize))
                    {
                        for (int x = 0; x <= resizedTarget.cols() - protoW; x += Mathf.Max(1, stepSize))
                        {
                            Rect roi = new Rect(x, y, protoW, protoH);
                            using Mat window = new Mat(resizedTarget, roi);

                            double sim = CompareImages(currentProto, window);
                            if (sim > maxSim)
                            {
                                maxSim = sim;
                                maxBox = new Rect(x, y, protoW, protoH);
                            }
                        }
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

        /// <summary>Mean-square error between two same-sized Mats. Lower = more similar.</summary>
        /// <param name="img1">First image matrix.</param>
        /// <param name="img2">Second image matrix, same dimensions as <paramref name="img1"/>.</param>
        /// <returns>Average squared per-channel difference across all pixels.</returns>
        private double MeanSquareError(Mat img1, Mat img2)
        {
            /* <summary>Snippet: compute per-pixel squared difference and average across all channels.</summary> */
            Mat diff = new Mat();
            Core.subtract(img1, img2, diff);
            diff.convertTo(diff, CvType.CV_32F);

            Mat squared = new Mat();
            Core.multiply(diff, diff, squared);

            Scalar sumScalar = Core.sumElems(squared);
            double totalSum = sumScalar.val[0] + sumScalar.val[1] + sumScalar.val[2];

            double pixels = img1.rows() * img1.cols() * img1.channels();
            double mse = totalSum / pixels;

            diff.Dispose();
            squared.Dispose();

            return mse;
        }

        /// <summary>Returns inverse of MSE - higher means more similar.</summary>
        /// <param name="img1">First image matrix.</param>
        /// <param name="img2">Second image matrix.</param>
        /// <returns>Inverse-MSE similarity score. Returns <see cref="double.MaxValue"/> for identical inputs.</returns>
        private double CompareImages(Mat img1, Mat img2)
        {
            /* <summary>Snippet: invert MSE so higher scores indicate stronger template similarity.</summary> */
            double mse = MeanSquareError(img1, img2);
            if (mse == 0) return double.MaxValue;
            return 1.0 / mse;
        }
    }
}
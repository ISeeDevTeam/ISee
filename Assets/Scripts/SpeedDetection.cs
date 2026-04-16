using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using OpenCVForUnity.UnityIntegration;
using UnityEngine;
using Rect = OpenCVForUnity.CoreModule.Rect;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Template-matching based speed-sign detector.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable speed-sign detection.
    /// </summary>
    public class SpeedDetection : MonoBehaviour, IDetector
    {
        [Header("Template")]
        [Tooltip("Prototype speed-sign image used for matching.")]
        [SerializeField] private Texture2D speedPrototypeTexture;

        [Header("Detection")]
        [Tooltip("Lower value = more precise but slower.")]
        [SerializeField] private int stepSize = 4;
        [Tooltip("Minimum accepted normalized cross-correlation confidence (0.0 to 1.0). Default ~0.55")]
        [SerializeField] private double similarityThreshold = 0.55;

        [Header("Notifications")]
        [Tooltip("Optional PopupController to show a message on first detection.")]
        [SerializeField] private PopupController popupController;
        [SerializeField] private string detectedMessage = "Speed sign detected";

        private Mat m_PrototypeMat;
        private bool m_WasPresent;

        public void Initialize(int width, int height)
        {
            if (speedPrototypeTexture == null)
            {
                Debug.LogWarning("[SpeedDetection] No prototype texture assigned.");
                return;
            }

            m_PrototypeMat?.Dispose();
            m_PrototypeMat = new Mat(speedPrototypeTexture.height, speedPrototypeTexture.width, CvType.CV_8UC3);
            
            try 
            {
                OpenCVMatUtils.Texture2DToMat(speedPrototypeTexture, m_PrototypeMat);
            }
            catch (System.Exception)
            {
                RenderTexture tmp = RenderTexture.GetTemporary(speedPrototypeTexture.width, speedPrototypeTexture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(speedPrototypeTexture, tmp);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = tmp;
                Texture2D readableText = new Texture2D(speedPrototypeTexture.width, speedPrototypeTexture.height, TextureFormat.RGBA32, false);
                readableText.ReadPixels(new UnityEngine.Rect(0, 0, tmp.width, tmp.height), 0, 0);
                readableText.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(tmp);
                
                OpenCVMatUtils.Texture2DToMat(readableText, m_PrototypeMat);
                Destroy(readableText);
            }
        }

        public bool ProcessFrame(Mat rgbMat)
        {
            if (m_PrototypeMat == null || m_PrototypeMat.empty())
                return false;

            Rect bestMatch = FindBestMatch(rgbMat, m_PrototypeMat, out double bestSimilarity);
            bool hasDetection = bestMatch.width > 0 && bestMatch.height > 0 && bestSimilarity >= similarityThreshold;

            if (hasDetection)
            {
                Debug.LogWarning($"[SpeedDetection] Peak Confidence: {bestSimilarity:F3} | Required Threshold: {similarityThreshold}");
                Scalar boxColor = new Scalar(0, 255, 255); // yellow for speed sign
                int thickness = 3;
                
                Imgproc.rectangle(rgbMat,
                    new Point(bestMatch.x, bestMatch.y),
                    new Point(bestMatch.x + bestMatch.width, bestMatch.y + bestMatch.height),
                    boxColor, thickness);

                string labelText = "Speed Sign";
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
                Imgproc.putText(rgbMat, labelText, new Point(bgX1 + padding, bgY2 - padding), fontFace, fontScale, new Scalar(0, 0, 0, 255), textThickness);
            }

            if (popupController != null && hasDetection && !m_WasPresent)
                popupController.ShowIfNotVisible(string.IsNullOrEmpty(detectedMessage) ? null : detectedMessage);

            m_WasPresent = hasDetection;
            return hasDetection;
        }

        public void Dispose()
        {
            m_PrototypeMat?.Dispose();
            m_PrototypeMat = null;
        }

        public Rect FindBestMatch(Texture2D targetImage, Texture2D speedPrototype)
        {
            Mat target = new Mat(targetImage.height, targetImage.width, CvType.CV_8UC3);
            Mat prototype = new Mat(speedPrototype.height, speedPrototype.width, CvType.CV_8UC3);

            OpenCVMatUtils.Texture2DToMat(targetImage, target);
            OpenCVMatUtils.Texture2DToMat(speedPrototype, prototype);

            Rect result = FindBestMatch(target, prototype, out _);

            target.Dispose();
            prototype.Dispose();

            return result;
        }

        private Rect FindBestMatch(Mat targetImage, Mat speedPrototype, out double bestSimilarity)
        {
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
            if (speedPrototype.channels() == 4)
                Imgproc.cvtColor(speedPrototype, currentProto, Imgproc.COLOR_RGBA2RGB);
            else if (speedPrototype.channels() == 1)
                Imgproc.cvtColor(speedPrototype, currentProto, Imgproc.COLOR_GRAY2RGB);
            else speedPrototype.copyTo(currentProto);

            Mat target3C = new Mat();
            if (resizedTarget.channels() == 4)
                Imgproc.cvtColor(resizedTarget, target3C, Imgproc.COLOR_RGBA2RGB);
            else if (resizedTarget.channels() == 1)
                Imgproc.cvtColor(resizedTarget, target3C, Imgproc.COLOR_GRAY2RGB);
            else resizedTarget.copyTo(target3C);

            while (true)
            {
                int protoH = currentProto.rows();
                int protoW = currentProto.cols();

                if (protoH >= minSize && protoW >= minSize && protoH <= maxSize && protoW <= maxSize)
                {
                    using Mat resultInfo = new Mat();
                    Imgproc.matchTemplate(target3C, currentProto, resultInfo, Imgproc.TM_CCOEFF_NORMED);

                    Core.MinMaxLocResult mmr = Core.minMaxLoc(resultInfo);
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

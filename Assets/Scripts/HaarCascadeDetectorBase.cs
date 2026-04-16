using UnityEngine;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;
using System.IO;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Reusable base for any Haar-cascade–based detector.
    /// Subclasses only need to supply the cascade filename, detection parameters,
    /// a box colour, and optional popup logic.
    ///
    /// Usage:
    ///   public class CarDetector : HaarCascadeDetectorBase
    ///   {
    ///       protected override string CascadeFileName => "cars.xml";
    ///       …
    ///   }
    /// </summary>
    public abstract class HaarCascadeDetectorBase : MonoBehaviour, IDetector
    {
        // -------------------------------------------------------------------------
        // Subclass must supply
        // -------------------------------------------------------------------------

        /// <summary>Filename of the cascade XML in StreamingAssets.</summary>
        protected abstract string CascadeFileName { get; }

        /// <summary>Colour of the drawn bounding box (R, G, B, A in 0-255).</summary>
        protected abstract Scalar BoxColor { get; }

        // -------------------------------------------------------------------------
        // Optional overrides
        // -------------------------------------------------------------------------

        /// <summary>Scale factor for detectMultiScale (default 1.1).</summary>
        protected virtual double ScaleFactor  => 1.1;
        /// <summary>Min neighbours (default 3).</summary>
        protected virtual int    MinNeighbors => 3;
        /// <summary>Minimum detection size (default 24×24).</summary>
        protected virtual Size   MinSize      => new Size(24, 24);
        /// <summary>Maximum detection size (0 = unconstrained).</summary>
        protected virtual Size   MaxSize      => new Size();
        
        protected virtual string Label      =>  null;
        protected virtual int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected virtual double FontScale  => 0.4;
        protected virtual int    Thickness  => 1;
        protected virtual int    Padding    => 2;
        protected virtual Scalar TextColor  => new Scalar(255, 255, 255, 255);

        // -------------------------------------------------------------------------
        // Inspector – shared notification wiring
        // -------------------------------------------------------------------------
        [Header("Notifications")]
        [Tooltip("Optional PopupController to show a message on first detection.")]
        public PopupController popupController;
        [Tooltip("Message shown when the object is first detected.")]
        public string detectedMessage = "Object detected";

        // -------------------------------------------------------------------------
        // Private state
        // -------------------------------------------------------------------------
        private CascadeClassifier m_Cascade;
        private Mat               m_GrayMat;
        private MatOfRect         m_Detections;
        protected bool            m_WasPresent;

        public bool IsPresent => m_WasPresent;

        // -------------------------------------------------------------------------
        // IDetector
        // -------------------------------------------------------------------------
        /// <summary>
        /// Allocates grayscale buffers and loads the configured cascade classifier.
        /// </summary>
        /// <param name="width">Incoming frame width in pixels.</param>
        /// <param name="height">Incoming frame height in pixels.</param>
        public void Initialize(int width, int height)
        {
            /* <summary>Snippet: allocate grayscale and detection buffers sized to the current camera frame.</summary> */
            m_GrayMat    = new Mat(height, width, CvType.CV_8UC1);
            m_Detections = new MatOfRect();

            /* <summary>Snippet: load cascade classifier from StreamingAssets after buffer allocation.</summary> */
            LoadCascade();
        }

        /// <summary>
        /// Runs cascade detection on the given RGB frame and draws annotations in-place.
        /// </summary>
        /// <param name="rgbMat">Current camera frame in upright RGB format.</param>
        public bool ProcessFrame(Mat rgbMat)
        {
            /* <summary>Snippet: skip processing if cascade has not loaded or is invalid.</summary> */
            if (m_Cascade == null || m_Cascade.empty())
                return false;

            // Grayscale + histogram equalisation
            /* <summary>Snippet: normalize luminance before Haar evaluation for more stable detections.</summary> */
            Imgproc.cvtColor(rgbMat, m_GrayMat, Imgproc.COLOR_RGB2GRAY);
            Imgproc.equalizeHist(m_GrayMat, m_GrayMat);
            
            // Refer to https://chatgpt.com/s/t_69c407333a7881919fe4a4b240df538b for more details on what each parameter in detectMultiScale does
            /* <summary>Snippet: run detectMultiScale with detector-specific tuning overrides.</summary> */
            m_Cascade.detectMultiScale(
                m_GrayMat, m_Detections,
                ScaleFactor, MinNeighbors,
                Objdetect.CASCADE_SCALE_IMAGE,
                MinSize, MaxSize);

            OpenCVForUnity.CoreModule.Rect[] rects = m_Detections.toArray();
            bool hasDetections = rects != null && rects.Length > 0;

            /* <summary>Snippet: draw each detection and delegate extra overlays to subclass hook logic.</summary> */
            foreach (var r in rects)
            {
                Imgproc.rectangle(rgbMat,
                    new Point(r.x, r.y),
                    new Point(r.x + r.width, r.y + r.height),
                    BoxColor, Thickness);

                // Subclasses can override to add labels, landmarks, etc.
                OnDrawDetection(rgbMat, r);
            }

            /* <summary>Snippet: trigger popup only on the first frame where detections appear.</summary> */
            if (popupController != null)
            {
                if (hasDetections && !m_WasPresent)
                    popupController.Show(detectedMessage);
            }

            m_WasPresent = hasDetections;
            return hasDetections;
        }

        /// <summary>
        /// Releases detector resources created during initialization.
        /// </summary>
        public void Dispose()
        {
            /* <summary>Snippet: release all OpenCV objects owned by this detector instance.</summary> */
            m_GrayMat?.Dispose();
            m_Detections?.Dispose();
            m_Cascade?.Dispose();
        }

        // -------------------------------------------------------------------------
        // Optional hook — override to draw labels, landmarks, etc.
        // -------------------------------------------------------------------------
        /// <summary>
        /// Draws a filled label background and text for a single detection rectangle.
        /// </summary>
        /// <param name="rgbMat">Frame buffer used for annotation rendering.</param>
        /// <param name="rect">Detected object bounds in pixel coordinates.</param>
        private void OnDrawDetection(Mat rgbMat, OpenCVForUnity.CoreModule.Rect rect)
        {
            /* <summary>Snippet: compute label text bounds to size a filled background rectangle.</summary> */
            // Measure the text so we can draw a filled background rectangle behind it
            int baseline = 0;
            Size textSize = Imgproc.getTextSize(Label, FontFace, FontScale, Thickness, new int[]{ baseline });
        
            // Top-left corner of the background pill — sit it just above the bounding box
            int bgX1 = rect.x;
            int bgY1 = rect.y - (int)textSize.height - Padding * 2;
            int bgX2 = rect.x + (int)textSize.width  + Padding * 2;
            int bgY2 = rect.y;
        
            /* <summary>Snippet: clamp label background to image bounds to avoid clipping above the frame.</summary> */
            // Clamp so the label never goes off the top of the frame
            if (bgY1 < 0)
            {
                bgY2 -= bgY1;   // shift down by the overshoot
                bgY1  = 0;
            }
        
            /* <summary>Snippet: draw filled label background then render foreground text for readability.</summary> */
            // Filled background rectangle (same purple as the box)
            Imgproc.rectangle(
                rgbMat,
                new Point(bgX1, bgY1),
                new Point(bgX2, bgY2),
                BoxColor,
                -1);  // -1 = filled
        
            // Text drawn on top of the background rectangle
            Imgproc.putText(
                rgbMat,
                Label,
                new Point(bgX1 + Padding, bgY2 - Padding),
                FontFace,
                FontScale,
                TextColor,
                Thickness);
        }

        // -------------------------------------------------------------------------
        // Cascade loading (handles Android StreamingAssets)
        // -------------------------------------------------------------------------
        /// <summary>
        /// Loads the configured Haar cascade classifier from StreamingAssets.
        /// </summary>
        private void LoadCascade()
        {
            /* <summary>Snippet: resolve cascade path from StreamingAssets and Android persistent cache.</summary> */
            string cascadePath = Path.Combine(Application.streamingAssetsPath, CascadeFileName);

#if UNITY_ANDROID && !UNITY_EDITOR
            string dest = Path.Combine(Application.persistentDataPath, CascadeFileName);
            if (!File.Exists(dest))
                File.WriteAllBytes(dest, ReadStreamingAsset(cascadePath));
            cascadePath = dest;
#endif

            /* <summary>Snippet: fail fast with diagnostics if the cascade file is missing or unreadable.</summary> */
            if (!File.Exists(cascadePath))
            {
                Debug.LogError($"[{GetType().Name}] Cascade not found: {cascadePath}");
                return;
            }

            /* <summary>Snippet: construct and validate the classifier before entering the detection loop.</summary> */
            m_Cascade = new CascadeClassifier(cascadePath);
            if (m_Cascade == null || m_Cascade.empty())
            {
                Debug.LogError($"[{GetType().Name}] Failed to load cascade: {cascadePath}");
                return;
            }

            Debug.Log($"[{GetType().Name}] Loaded cascade: {cascadePath}");
        }

        /// <summary>
        /// Reads a file from StreamingAssets into memory.
        /// </summary>
        /// <param name="path">Absolute or platform-specific StreamingAssets path.</param>
        /// <returns>Raw file bytes returned by UnityWebRequest.</returns>
        private static byte[] ReadStreamingAsset(string path)
        {
            /* <summary>Snippet: synchronously download StreamingAssets bytes through UnityWebRequest.</summary> */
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


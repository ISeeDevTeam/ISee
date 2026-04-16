using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects faces using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class FaceDetector : HaarCascadeDetectorBase
    {
        [Header("UI Feedback")]
        [Tooltip("Person icon UI Image piece to blink when a face is detected.")]
        public Image personIcon;

        private float blinkTimer = 0f;
        private bool isIconVisible = false;
        private float absenceTimer = 0f;

        protected override string CascadeFileName => "haarcascade_frontalface_default.xml";
        protected override Scalar BoxColor        => new Scalar(255, 0, 0, 255); // red

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.055;
        protected override int    MinNeighbors => 15;
        protected override Size   MinSize      => new Size(12, 12);
        
        protected override string Label      =>  "Face";

        private void Update()
        {
            if (personIcon == null) return;

            if (IsPresent)
            {
                absenceTimer = 0f; // reset absence timer
                blinkTimer += Time.deltaTime;
                if (blinkTimer >= 1f)
                {
                    blinkTimer = 0f;
                    isIconVisible = !isIconVisible;
                    personIcon.enabled = isIconVisible;
                }
            }
            else
            {
                absenceTimer += Time.deltaTime;
                if (absenceTimer > 2f)
                {
                    if (personIcon.enabled)
                    {
                        personIcon.enabled = false;
                        isIconVisible = false;
                        blinkTimer = 0f;
                    }
                }
            }
        }
    }
}
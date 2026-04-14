using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects pedestrians or people using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class PedestrianDetector : HaarCascadeDetectorBase
    {
        [Header("UI Feedback")]
        [Tooltip("Person icon UI Image piece to blink when pedestrians are detected.")]
        public Image personIcon;

        private float blinkTimer = 0f;
        private bool isIconVisible = false;
        private float absenceTimer = 0f;

        protected override string CascadeFileName => "haarcascade_fullbody.xml";
        protected override Scalar BoxColor        => new Scalar(128, 0, 128, 255); // purple

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.05;
        protected override int    MinNeighbors => 10;
        protected override Size   MinSize      => new Size(10, 20);
        
        protected override string Label      =>  "Pedestrian";

        private void Update()
        {
            if (personIcon == null) return;

            if (IsPresent)
            {
                absenceTimer = 0f; // reset absence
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
                if (absenceTimer >= 2f)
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
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects faces using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class CarSpeedDetector : HaarCascadeDetectorBase
    {
        protected override string CascadeFileName => "myhaar.xml";
        protected override Scalar BoxColor        => new Scalar(255, 0, 0, 255); // red

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.10;
        protected override int    MinNeighbors => 10;
        protected override Size   MinSize      => new Size(12, 12);
        
        protected override string Label      =>  "CarSpeed";
    }
}
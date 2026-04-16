using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects cars using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class CarDetector : HaarCascadeDetectorBase
    {
        protected override string CascadeFileName => "cars.xml";
        protected override Scalar BoxColor        => new Scalar(255, 255, 0, 255); // yellow

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.075; // Slightly stricter than default, but not too high
        protected override int    MinNeighbors => 15;    // Balanced neighbors
        protected override Size   MinSize      => new Size(40, 40); // Larger minimum size
        
        protected override string Label      =>  "Car";

        protected override Scalar TextColor => new Scalar(0, 0, 0, 255); // BLACK
    }
}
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
        protected override double ScaleFactor  => 1.07;
        protected override int    MinNeighbors => 16;
        protected override Size   MinSize      => new Size(48, 48);
        
        protected override string Label      =>  "Car";
        protected override int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected override double FontScale  => 0.6;
        protected override int    Thickness  => 2;
        protected override int    Padding    => 4;
    }
}
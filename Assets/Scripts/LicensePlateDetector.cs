using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects license plates using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable plate detection.
    /// </summary>
    public class LicensePlateDetector : HaarCascadeDetectorBase
    {
        protected override string CascadeFileName => "haarcascade_russian_plate_number.xml";
        protected override Scalar BoxColor        => new Scalar(0, 0, 255, 255); // blue

        protected override double ScaleFactor  => 1.10;
        protected override int    MinNeighbors => 10;
        protected override Size   MinSize      => new Size(70, 40);
        
        protected override string Label      =>  "LicensePlate";
    }
}
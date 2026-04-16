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

        protected override double ScaleFactor  => 1.08;
        protected override int    MinNeighbors => 5;
        protected override Size   MinSize      => new Size(120, 60);
        
        protected override Size   MaxSize      => new Size(740, 370);
        
        protected override string Label      =>  "LicensePlate";
    }
}
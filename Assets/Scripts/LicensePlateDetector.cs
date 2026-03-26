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

        protected override double ScaleFactor  => 1.1;
        protected override int    MinNeighbors => 4;
        protected override Size   MinSize      => new Size(60, 20);
        
        protected override string Label      =>  "LicensePlate";
        protected override int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected override double FontScale  => 0.6;
        protected override int    Thickness  => 2;
        protected override int    Padding    => 4;
    }
}
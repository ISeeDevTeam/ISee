using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects faces using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class FaceDetector : HaarCascadeDetectorBase
    {
        protected override string CascadeFileName => "haarcascade_frontalface_default.xml";
        protected override Scalar BoxColor        => new Scalar(255, 0, 0, 255); // red

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.05;
        protected override int    MinNeighbors => 10;
        protected override Size   MinSize      => new Size(25, 25);
        
        protected override string Label      =>  "Face";
        protected override int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected override double FontScale  => 0.6;
        protected override int    Thickness  => 2;
        protected override int    Padding    => 4;
    }
}
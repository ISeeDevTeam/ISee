using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects pedestrians or people using a Haar cascade.
    /// Add this component alongside <see cref="ARCameraProcessor"/> to enable car detection.
    /// </summary>
    public class PedestrianDetector : HaarCascadeDetectorBase
    {
        protected override string CascadeFileName => "haarcascades/haarcascade_fullbody.xml";
        protected override Scalar BoxColor        => new Scalar(128, 0, 128, 255); // purple

        // Tweak detectMultiScale parameters via the base-class overrides if needed:
        protected override double ScaleFactor  => 1.04;
        protected override int    MinNeighbors => 3;
        protected override Size   MinSize      => new Size(20, 40);
        
        protected override string Label      =>  "Pedestrian";
        protected override int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected override double FontScale  => 0.6;
        protected override int    Thickness  => 2;
        protected override int    Padding    => 4;
    }
}
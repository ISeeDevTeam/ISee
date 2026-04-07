using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Detects traffic lights using a Haar cascade.
    /// Add this component alongside ARCameraProcessor to enable detection.
    /// </summary>
    public class TrafficLightDetector : HaarCascadeDetectorBase
    {
        // Use the XML you provided (rename it locally if needed)
        protected override string CascadeFileName => "trafficLightCascade.xml";

        // Bright red box (easy to see)
        protected override Scalar BoxColor => new Scalar(255, 0, 0, 255);

        // Traffic lights are smaller & farther than cars → tighter tuning
        protected override double ScaleFactor  => 1.05;
        protected override int    MinNeighbors => 10;

        // Smaller detection window than cars
        protected override Size   MinSize => new Size(24, 48);
        
        protected override string Label      =>  "TrafficLight";
        protected override int    FontFace   => Imgproc.FONT_HERSHEY_SIMPLEX;
        protected override double FontScale  => 0.6;
        protected override int    Thickness  => 2;
        protected override int    Padding    => 4;
    }
}
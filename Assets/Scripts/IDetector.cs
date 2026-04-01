using OpenCVForUnity.CoreModule;
using System.Collections.Generic;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Contract for all detection modules.
    /// ARCameraProcessor calls Initialize once, then ProcessFrame every detection tick.
    /// </summary>
    public interface IDetector
    {
        /// <summary>Called once when the camera resolution is known.</summary>
        /// <param name="width">Frame width in pixels.</param>
        /// <param name="height">Frame height in pixels.</param>
        void Initialize(int width, int height);

        /// <summary>
        /// Run detection on <paramref name="rgbMat"/> and draw results onto it in-place.
        /// Called at the configured detection interval, not every camera frame.
        /// </summary>
        /// <param name="rgbMat">Full-resolution, upright RGB Mat. Draw bounding boxes here.</param>
        void ProcessFrame(Mat rgbMat);

        /// <summary>Free any OpenCV resources (Mats, classifiers, nets, …).</summary>
        void Dispose();
    }
}
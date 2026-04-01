using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using Unity.XR.XREAL.Samples;
using UnityEngine;
using Rect = OpenCVForUnity.CoreModule.Rect;

public class StopSignDetector : MonoBehaviour
{
    /// <summary>
    /// Finds the best matching region of stopPrototype inside targetImage using
    /// sliding-window + image pyramid comparison (mean-square-error similarity).
    /// </summary>
    /// <param name="targetImage">The scene image to search within (as Texture2D).</param>
    /// <param name="stopPrototype">The prototype/template to search for (as Texture2D).</param>
    /// <returns>A Rect representing the best-match bounding box in targetImage.</returns>
    public Rect FindBestMatch(Texture2D targetImage, Texture2D stopPrototype)
    {
        // Convert Texture2D → OpenCV Mat
        Mat target = new Mat(targetImage.height, targetImage.width, CvType.CV_8UC3);
        Mat prototype = new Mat(stopPrototype.height, stopPrototype.width, CvType.CV_8UC3);

        Utils.texture2DToMat(targetImage, target);
        Utils.texture2DToMat(stopPrototype, prototype);

        // Resize target to width 500 (preserving aspect ratio)
        float aspectRatio = (float)target.rows() / target.cols();
        int newWidth = 500;
        int newHeight = Mathf.RoundToInt(newWidth * aspectRatio);
        Imgproc.resize(target, target, new Size(newWidth, newHeight));

        double maxSim = -1;
        Rect maxBox = new Rect(0, 0, 0, 0);

        // --- Image Pyramid ---
        float scale = 1.5f;
        int minSize = 50;
        int maxSize = target.rows();

        Mat currentProto = prototype.clone();

        while (true)
        {
            int protoH = currentProto.rows();
            int protoW = currentProto.cols();

            if (protoH >= minSize && protoW >= minSize &&
                protoH <= maxSize && protoW <= maxSize)
            {
                // --- Sliding Window ---
                int stepSize = 2;

                for (int y = 0; y < target.rows(); y += stepSize)
                {
                    for (int x = 0; x < target.cols(); x += stepSize)
                    {
                        // Bounds check - skip if window goes out of bounds
                        if (y + protoH > target.rows() || x + protoW > target.cols())
                            continue;

                        // Extract window from target
                        Rect roi = new Rect(x, y, protoW, protoH);
                        Mat window = new Mat(target, roi);

                        if (window.rows() != protoH || window.cols() != protoW)
                        {
                            window.Dispose();
                            continue;
                        }

                        double sim = CompareImages(currentProto, window);
                        if (sim > maxSim)
                        {
                            maxSim = sim;
                            maxBox = new Rect(x, y, protoH, protoW);
                        }

                        window.Dispose();
                    }
                }
            }

            // Downsample prototype for next pyramid level
            int newW = Mathf.RoundToInt(currentProto.cols() / scale);
            if (newW < minSize) break;

            Mat resized = new Mat();
            Imgproc.resize(currentProto, resized,
                new Size(newW, Mathf.RoundToInt(currentProto.rows() / scale)));
            currentProto.Dispose();
            currentProto = resized;

            if (currentProto.rows() < minSize || currentProto.cols() < minSize)
                break;
        }

        currentProto.Dispose();

        // Draw bounding box on target (optional visual debug)
        int buff1 = 10;
        Point topLeft = new Point(maxBox.x - buff1 / 2f, maxBox.y - buff1 / 2f);
        Point bottomRight = new Point(
            maxBox.x + maxBox.width + buff1 / 2f,
            maxBox.y + maxBox.height + buff1 / 2f
        );
        Imgproc.rectangle(target, topLeft, bottomRight, new Scalar(0, 255, 0), 2);

        Debug.Log($"Best match similarity: {maxSim}");
        Debug.Log($"Best match box: x={maxBox.x}, y={maxBox.y}, w={maxBox.width}, h={maxBox.height}");

        // Clean up
        target.Dispose();
        prototype.Dispose();

        return maxBox;
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>Mean-square error between two same-sized Mats. Lower = more similar.</summary>
    /// <param name="img1">First image matrix.</param>
    /// <param name="img2">Second image matrix, same dimensions as <paramref name="img1"/>.</param>
    /// <returns>Average squared per-channel difference across all pixels.</returns>
    private double MeanSquareError(Mat img1, Mat img2)
    {
        Mat diff = new Mat();
        Core.subtract(img1, img2, diff);
        diff.convertTo(diff, CvType.CV_32F);

        Mat squared = new Mat();
        Core.multiply(diff, diff, squared);

        Scalar sumScalar = Core.sumElems(squared);
        double totalSum = sumScalar.val[0] + sumScalar.val[1] + sumScalar.val[2];

        double pixels = img1.rows() * img1.cols() * img1.channels();
        double mse = totalSum / pixels;

        diff.Dispose();
        squared.Dispose();

        return mse;
    }

    /// <summary>Returns inverse of MSE — higher means more similar.</summary>
    /// <param name="img1">First image matrix.</param>
    /// <param name="img2">Second image matrix.</param>
    /// <returns>Inverse-MSE similarity score. Returns <see cref="double.MaxValue"/> for identical inputs.</returns>
    private double CompareImages(Mat img1, Mat img2)
    {
        double mse = MeanSquareError(img1, img2);
        if (mse == 0) return double.MaxValue; // Identical images
        return 1.0 / mse;
    }
}
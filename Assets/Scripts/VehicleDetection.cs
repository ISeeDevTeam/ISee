using System;
using OpenCvSharp;

public class CarDetector
{
    private readonly CascadeClassifier _carCascade;

    public CarDetector(string cascadePath)
    {
        if (!System.IO.File.Exists(cascadePath))
            throw new Exception("Could not find cascade file: " + cascadePath);

        _carCascade = new CascadeClassifier(cascadePath);
    }

    public Mat DetectAndDraw(Mat frame)
    {
        if (frame.Empty())
            return frame;

        // Convert to grayscale
        using var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);

        // Detect cars
        Rect[] cars = _carCascade.DetectMultiScale(
            gray,
            scaleFactor: 1.1,
            minNeighbors: 3,
            minSize: new Size(40, 40)
        );

        // Draw boxes
        foreach (var car in cars)
        {
            Cv2.Rectangle(frame, car, Scalar.Red, 2);
        }

        return frame;
    }
}
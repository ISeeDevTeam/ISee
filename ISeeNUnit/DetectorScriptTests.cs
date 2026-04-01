using NUnit.Framework;

namespace ISeeNUnit;

public class DetectorScriptTests
{
    [Test]
    public void CarDetector_HasExpectedCascadeAndLabelConfig()
    {
        var src = ScriptTestHelpers.ReadScript("CarDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "CascadeFileName => \"cars.xml\"",
            "Label      =>  \"Car\"",
            "MinNeighbors => 16");
    }

    [Test]
    public void CarSpeedDetector_HasExpectedCascadeAndLabelConfig()
    {
        var src = ScriptTestHelpers.ReadScript("CarSpeedDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "CascadeFileName => \"myhaar.xml\"",
            "Label      =>  \"CarSpeed\"",
            "MinSize      => new Size(25, 25)");
    }

    [Test]
    public void FaceDetector_HasExpectedCascadeAndThresholdConfig()
    {
        var src = ScriptTestHelpers.ReadScript("FaceDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "haarcascade_frontalface_default.xml",
            "Label      =>  \"Face\"",
            "ScaleFactor  => 1.05");
    }

    [Test]
    public void FaceDetectorDNN_AppliesConfidenceAndInvalidBoxFiltering()
    {
        var src = ScriptTestHelpers.ReadScript("FaceDetectorDNN.cs");
        ScriptTestHelpers.AssertContains(src,
            "if (conf < confidenceThreshold) continue;",
            "if (w <= 0 || h <= 0) continue;",
            "ShowIfNotVisible",
            "m_WasPresent = m_LastFaces.Count > 0");
    }

    [Test]
    public void HaarCascadeDetectorBase_UsesCascadeAndPopupTransitionLogic()
    {
        var src = ScriptTestHelpers.ReadScript("HaarCascadeDetectorBase.cs");
        ScriptTestHelpers.AssertContains(src,
            "m_Cascade.detectMultiScale",
            "if (hasDetections && !m_WasPresent)",
            "popupController.Show(detectedMessage)",
            "m_WasPresent = hasDetections");
    }

    [Test]
    public void HaarCascadeDetectorBase_HasLabelDrawingAndResourceCleanup()
    {
        var src = ScriptTestHelpers.ReadScript("HaarCascadeDetectorBase.cs");
        ScriptTestHelpers.AssertContains(src,
            "private void OnDrawDetection",
            "Imgproc.putText",
            "m_GrayMat?.Dispose();",
            "m_Cascade?.Dispose();");
    }

    [Test]
    public void LicensePlateDetector_HasExpectedCascadeAndMinimumSize()
    {
        var src = ScriptTestHelpers.ReadScript("LicensePlateDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "haarcascade_russian_plate_number.xml",
            "MinSize      => new Size(280, 140)",
            "Label      =>  \"LicensePlate\"");
    }

    [Test]
    public void PedestrianDetector_HasExpectedCascadeAndLabelConfig()
    {
        var src = ScriptTestHelpers.ReadScript("PedestrianDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "haarcascade_fullbody.xml",
            "Label      =>  \"Pedestrian\"",
            "MinNeighbors => 9");
    }

    [Test]
    public void StopSignDetector_UsesSlidingWindowAndInverseMseSimilarity()
    {
        var src = ScriptTestHelpers.ReadScript("StopSignDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "for (int y = 0; y < target.rows(); y += stepSize)",
            "double sim = CompareImages(currentProto, window);",
            "if (mse == 0) return double.MaxValue;",
            "return 1.0 / mse;");
    }

    [Test]
    public void TrafficLightDetector_HasExpectedCascadeAndSizeConstraints()
    {
        var src = ScriptTestHelpers.ReadScript("TrafficLightDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "trafficLightCascade.xml",
            "MinSize => new Size(24, 48)",
            "Label      =>  \"TrafficLight\"");
    }

    [Test]
    public void Yolov8LicensePlateDetector_RetainsDocumentedNmsAndIouPipeline()
    {
        var src = ScriptTestHelpers.ReadScript("Yolov8licenseplatedetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "NonMaxSuppression",
            "ComputeIoU",
            "DecodeOutput",
            "TARGET_CLASSES");
    }
}


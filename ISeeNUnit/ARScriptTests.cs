using NUnit.Framework;

namespace ISeeNUnit;

public class ARScriptTests
{
    [Test]
    public void ArCameraProcessor_UsesDetectorLifecycleResizedFrameAndIntervalThrottling()
    {
        var src = ScriptTestHelpers.ReadScript("ArCameraProcessor.cs");
        ScriptTestHelpers.AssertContains(src,
            "GetComponentsInChildren<IDetector>(includeInactive: true)",
            "d.Initialize(640, 360)",
            "d.ProcessFrame(m_ResizedRGBMat)",
            "d.Dispose()",
            "float interval = 1f / Mathf.Max(m_DetectionFPS, 0.1f)");
    }

    [Test]
    public void IDetector_DefinesInitializeBoolProcessAndDisposeContract()
    {
        var src = ScriptTestHelpers.ReadScript("IDetector.cs");
        ScriptTestHelpers.AssertContains(src,
            "void Initialize(int width, int height);",
            "bool ProcessFrame(Mat rgbMat);",
            "void Dispose();");
    }

    [Test]
    public void PlaneDetection_GuardsMissingOrInactiveSubsystem()
    {
        var src = ScriptTestHelpers.ReadScript("PlaneDetection.cs");
        ScriptTestHelpers.AssertContains(src,
            "_arPlaneManager == null || _arPlaneManager.subsystem == null || !_arPlaneManager.subsystem.running",
            "Detected plane:",
            "ARPlaneManager component not found on the GameObject.");
    }

    [Test]
    public void PlaneDetectionLogger_SubscribesAndLogsAddedPlanes()
    {
        var src = ScriptTestHelpers.ReadScript("PlaneDetectionLogger.cs");
        ScriptTestHelpers.AssertContains(src,
            "planesChanged += OnPlanesChanged",
            "planesChanged -= OnPlanesChanged",
            "New Plane Detected");
    }

    [Test]
    public void SpeedDetection_DefinesMinimalClassSkeleton()
    {
        var src = ScriptTestHelpers.ReadScript("SpeedDetection.cs");
        ScriptTestHelpers.AssertContains(src, "public class SpeedDetection");
    }
}


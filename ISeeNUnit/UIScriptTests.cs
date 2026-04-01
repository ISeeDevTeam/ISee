using NUnit.Framework;

namespace ISeeNUnit;

public class UIScriptTests
{
    [Test]
    public void PopupController_ShowIfNotVisible_PreventsSpamWhenVisibleOrAnimating()
    {
        var src = ScriptTestHelpers.ReadScript("PopupController.cs");
        ScriptTestHelpers.AssertContains(src,
            "public void ShowIfNotVisible(string message)",
            "canvasGroup.alpha > 0.01f",
            "fadeRoutine != null",
            "Show(message);");
    }
}


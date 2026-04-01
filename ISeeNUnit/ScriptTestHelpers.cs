using System;
using System.IO;
using NUnit.Framework;

namespace ISeeNUnit;

internal static class ScriptTestHelpers
{
    internal static string FindScriptsDirectory()
    {
        var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (dir != null)
        {
            var scriptsPath = Path.Combine(dir.FullName, "Assets", "Scripts");
            if (Directory.Exists(scriptsPath))
                return scriptsPath;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Assets/Scripts from test output directory.");
    }

    internal static string ReadScript(string fileName)
    {
        var path = Path.Combine(FindScriptsDirectory(), fileName);
        Assert.That(File.Exists(path), Is.True, $"Missing script: {path}");
        return File.ReadAllText(path);
    }

    internal static void AssertContains(string text, params string[] expectedSnippets)
    {
        foreach (var snippet in expectedSnippets)
            Assert.That(text.Contains(snippet, StringComparison.Ordinal), Is.True, $"Expected snippet not found: {snippet}");
    }
}
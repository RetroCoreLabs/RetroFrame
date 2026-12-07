//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.IO;
using NUnit.Framework;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// Rules about RetroFrame's own source that a test with a window cannot see.
/// </summary>
[TestFixture]
public class SourceRulesTests
{
    /// <summary>
    /// No source file reads the global <c>Dispatcher.UIThread</c>. In headless tests it is reset before each test, and
    /// the first thread to read it becomes the UI thread, so a background task that reads it can take over the next
    /// test's UI thread (RetroCommander B11). Post to a control's own <c>Dispatcher</c>, taken on the screen's thread.
    /// </summary>
    [Test]
    public void NoSourceFile_ReadsTheGlobalUiThread()
    {
        string src = FindSource();
        Assert.That(Directory.Exists(src), Is.True, src);
        string[] files = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories);
        string found = string.Empty;
        for (int i = 0; i < files.Length; i++)
        {
            string[] lines = File.ReadAllLines(files[i]);
            for (int n = 0; n < lines.Length; n++)
            {
                string code = lines[n].TrimStart();
                if (code.StartsWith("//", System.StringComparison.Ordinal))
                    continue;
                if (code.Contains("Dispatcher.UIThread", System.StringComparison.Ordinal))
                    found += Path.GetRelativePath(src, files[i]) + ":" + (n + 1) + "\n";
            }
        }

        Assert.That(found, Is.Empty);
    }

    // RetroFrame.Avalonia's src folder, found by walking up from where the test program runs (tests/bin/<config>/<tfm>).
    // Not the compiler's file path: a deterministic CI build maps that to /_/, which does not exist on the machine.
    private static string FindSource()
    {
        DirectoryInfo? dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null)
        {
            string src = Path.Combine(dir.FullName, "src");
            if (Directory.Exists(Path.Combine(src, "Controls")))
                return src;
            dir = dir.Parent;
        }

        return "RetroFrame.Avalonia/src not found above " + System.AppContext.BaseDirectory;
    }
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.IO;
using System.Runtime.CompilerServices;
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
        string src = Path.GetFullPath(Path.Combine(Here(), "..", "src"));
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

    // The folder of this source file, given by the compiler.
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}

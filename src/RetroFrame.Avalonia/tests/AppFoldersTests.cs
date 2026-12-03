//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.IO;
using NUnit.Framework;
using RetroFrame.Avalonia.Storage;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The app folders: where they are, and the one-time copy from the old roaming folder (never deleting, never
/// overwriting). Every test works in its own temporary folder.
/// </summary>
[TestFixture]
public class AppFoldersTests
{
    private string _root = string.Empty;

    /// <summary>
    /// A fresh temporary folder for each test.
    /// </summary>
    [SetUp]
    public void MakeRoot()
    {
        _root = Path.Combine(Path.GetTempPath(), "RetroFrameTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    /// <summary>
    /// The temporary folder goes when the test ends.
    /// </summary>
    [TearDown]
    public void RemoveRoot()
    {
        Directory.Delete(_root, recursive: true);
    }

    /// <summary>
    /// Settings and themes under the documents root, data, logs and cache under the local root.
    /// </summary>
    [Test]
    public void Places()
    {
        AppFolders f = Folders();
        Assert.That(f.Settings, Is.EqualTo(Path.Combine(_root, "Documents", "RetroTest")));
        Assert.That(f.Themes, Is.EqualTo(Path.Combine(_root, "Documents", "RetroTest", "Themes")));
        Assert.That(f.Data, Is.EqualTo(Path.Combine(_root, "Local", "RetroTest")));
        Assert.That(f.Logs, Is.EqualTo(Path.Combine(_root, "Local", "RetroTest", "Logs")));
        Assert.That(f.Cache, Is.EqualTo(Path.Combine(_root, "Local", "RetroTest", "Cache")));
        f.Create();
        Assert.That(Directory.Exists(f.Themes) && Directory.Exists(f.Logs), Is.True);
        Assert.Throws<ArgumentException>(() => _ = new AppFolders("a/b", _root, _root, null));

        AppFolders real = AppFolders.For("RetroTest");
        Assert.That(real.Settings, Is.EqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RetroTest")));
        Assert.That(real.Data, Is.EqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RetroTest")));
    }

    /// <summary>
    /// A file and a folder are copied once from the old place; the old ones stay; a file already in the new place is
    /// never overwritten; a missing one is reported.
    /// </summary>
    [Test]
    public void CopyOld_OnceNeverDeletesNeverOverwrites()
    {
        AppFolders f = Folders();
        Directory.CreateDirectory(Path.Combine(f.Old!, "mounts", "inner"));
        File.WriteAllText(Path.Combine(f.Old!, "ui-settings.json"), "old");
        File.WriteAllText(Path.Combine(f.Old!, "mounts", "inner", "a.json"), "mount");

        CopyResult file = f.CopyOld("ui-settings.json", f.Settings);
        Assert.That(file.Outcome, Is.EqualTo(CopyOutcome.Copied));
        Assert.That(File.ReadAllText(file.NewPath), Is.EqualTo("old"));
        Assert.That(File.Exists(Path.Combine(f.Old!, "ui-settings.json")), Is.True, "The old file stays");

        CopyResult folder = f.CopyOld("mounts", f.Data);
        Assert.That(folder.Outcome, Is.EqualTo(CopyOutcome.Copied));
        Assert.That(File.ReadAllText(Path.Combine(f.Data, "mounts", "inner", "a.json")), Is.EqualTo("mount"));

        File.WriteAllText(file.NewPath, "new");
        File.WriteAllText(Path.Combine(f.Old!, "ui-settings.json"), "older");
        Assert.That(f.CopyOld("ui-settings.json", f.Settings).Outcome, Is.EqualTo(CopyOutcome.AlreadyThere));
        Assert.That(File.ReadAllText(file.NewPath), Is.EqualTo("new"), "Never overwritten");

        Assert.That(f.CopyOld("favourites.json", f.Settings).Outcome, Is.EqualTo(CopyOutcome.NoOldFile));
        Assert.That(new AppFolders("RetroTest", _root, _root, null).CopyOld("x", _root).Outcome, Is.EqualTo(CopyOutcome.NoOldFile));
    }

    private AppFolders Folders()
    {
        return new AppFolders("RetroTest", Path.Combine(_root, "Documents"), Path.Combine(_root, "Local"), Path.Combine(_root, "Roaming"));
    }
}

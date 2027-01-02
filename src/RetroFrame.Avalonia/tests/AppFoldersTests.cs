//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RetroFrame.Storage;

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
    /// Settings, themes, machines and exports in the home folder; logs and cache in the hidden folder.
    /// </summary>
    [Test]
    public void Places()
    {
        AppFolders f = Folders();
        string home = Path.Combine(_root, "Home", "RetroTest");
        Assert.That(f.Home, Is.EqualTo(home));
        Assert.That(f.State, Is.EqualTo(HomeState.Default));
        Assert.That(f.Settings, Is.EqualTo(Path.Combine(home, "Settings")));
        Assert.That(f.Themes, Is.EqualTo(Path.Combine(home, "Themes")), "In the data root");
        Assert.That(f.Machines, Is.EqualTo(Path.Combine(home, "Machines")));
        Assert.That(f.Exports, Is.EqualTo(Path.Combine(home, "Exports")));
        Assert.That(f.Machine("Sun 3"), Is.EqualTo(Path.Combine(home, "Machines", "Sun 3")), "One folder per machine");
        Assert.Throws<ArgumentException>(() => f.Machine(".."));
        Assert.That(f.Logs, Is.EqualTo(Path.Combine(_root, "Local", "RetroTest", "Logs")));
        Assert.That(f.Cache, Is.EqualTo(Path.Combine(home, "Cache")), "In the data root");
        Assert.That(f.Pointer, Is.EqualTo(Path.Combine(home, AppFolders.PointerName)), "The pointer sits in the fixed folder");
        Assert.That(f.Create(), Is.True);
        Assert.That(Directory.Exists(f.Themes) && Directory.Exists(f.Logs) && Directory.Exists(f.Exports), Is.True);
        Assert.That(Directory.Exists(f.Machines), Is.False, "Machine folders are the app's to make");
        Assert.That(File.Exists(Path.Combine(home, AppFolders.MarkerName)), Is.True, "Marked as this app's");
        Assert.Throws<ArgumentException>(() => _ = new AppFolders("a/b", _root, _root, null));

        AppFolders real = AppFolders.For("RetroTest");
        Assert.That(real.DefaultHome, Is.EqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "RetroTest")));
        Assert.That(real.Data, Is.EqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "RetroTest")));
    }

    /// <summary>
    /// A new user on Linux has no ~/.local/share and ~/.config yet; the app's folders are still in them, and not in the
    /// folder the program was started from.
    /// </summary>
    [Test]
    [Platform(Include = "Linux")]
    [NonParallelizable] // the environment variables are process-wide
    public void For_ANewLinuxUser_WithoutTheDataFolders()
    {
        string? data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        string? config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        string newData = Path.Combine(_root, ".local", "share");
        string newConfig = Path.Combine(_root, ".config");
        try
        {
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", newData);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", newConfig);

            AppFolders f = AppFolders.For("RetroTest");

            Assert.That(f.Logs, Is.EqualTo(Path.Combine(newData, "RetroTest", "Logs")));
            Assert.That(f.Old, Is.EqualTo(Path.Combine(newConfig, "RetroTest")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", data);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", config);
        }
    }

    /// <summary>
    /// The whole home folder moves: copied, then used, the old one kept; the next start finds it through the note; a
    /// missing one is reported and never made; a folder picked by hand is checked; back to the default removes the note.
    /// </summary>
    [Test]
    public void MoveHome_FoundAgainAndChecked()
    {
        long free = 5;
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null, _ => free);
        f.Create();
        Directory.CreateDirectory(f.Machine("Sun 3"));
        File.WriteAllText(Path.Combine(f.Machine("Sun 3"), "disk.img"), "1234567890");
        string old = f.Home;
        string big = Path.Combine(_root, "BigDrive", "RetroTest");

        Assert.That(f.MoveHome(big).Outcome, Is.EqualTo(MoveOutcome.NotEnoughSpace));
        Assert.That(f.Home, Is.EqualTo(old));
        Assert.That(Directory.Exists(big), Is.False, "Nothing copied");

        int told = 0;
        string? toldHome = null;
        f.HomeChanged += h =>
        {
            told++;
            toldHome = h;
        };
        free = long.MaxValue;
        MoveResult r = f.MoveHome(big);
        Assert.That(told, Is.EqualTo(1), "Told once");
        Assert.That(toldHome, Is.EqualTo(big));
        Assert.That(r.Outcome, Is.EqualTo(MoveOutcome.Moved));
        Assert.That(f.Home, Is.EqualTo(big));
        Assert.That(f.State, Is.EqualTo(HomeState.Moved));
        Assert.That(File.ReadAllText(Path.Combine(big, "Machines", "Sun 3", "disk.img")), Is.EqualTo("1234567890"));
        Assert.That(Directory.Exists(old), Is.True, "The old folder is kept");
        Assert.That(new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null).Home, Is.EqualTo(big), "The next start finds it");

        Directory.Move(big, big + "-unplugged");
        AppFolders gone = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null);
        Assert.That(gone.State, Is.EqualTo(HomeState.Missing));
        Assert.That(gone.Create(), Is.False);
        Assert.That(Directory.Exists(big), Is.False, "A missing home is never made empty");

        string other = Path.Combine(_root, "Other");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "x.txt"), "x");
        Assert.That(gone.UseHome(other), Does.Contain("not a RetroTest folder"));
        Assert.That(gone.UseHome(big + "-unplugged"), Is.Null, "Its own folder, picked by hand");
        Assert.That(gone.State, Is.EqualTo(HomeState.Moved));

        gone.UseDefaultHome();
        Assert.That(gone.Home, Is.EqualTo(old));
        Assert.That(File.Exists(gone.Pointer), Is.False, "No pointer for the default");
    }

    /// <summary>
    /// RetroCore's case: the data stays in an existing folder (OneDrive\Documents\RetroCore) with its own layout; the
    /// pointer in the fixed folder names it, the marker is written into it and nothing else there is touched; the next
    /// start finds it through the pointer; a pointer left in the hidden folder by an earlier build is moved over.
    /// </summary>
    [Test]
    public void Pointer_TakesOverAnExistingFolder()
    {
        string onedrive = Path.Combine(_root, "OneDrive", "Documents", "RetroTest");
        Directory.CreateDirectory(Path.Combine(onedrive, "Machines", "Sun3", "HardDisks"));
        File.WriteAllText(Path.Combine(onedrive, "config.json"), "{}");
        AppFolders f = Folders();
        Assert.That(f.UseHome(onedrive), Does.Contain("not a RetroTest folder"), "Not without taking it over");
        Assert.That(f.UseHome(onedrive, takeOver: true), Is.Null);
        Assert.That(f.Home, Is.EqualTo(onedrive));
        Assert.That(File.Exists(Path.Combine(onedrive, AppFolders.MarkerName)), Is.True, "Marked");
        Assert.That(File.ReadAllText(Path.Combine(onedrive, "config.json")), Is.EqualTo("{}"), "Nothing else touched");
        Assert.That(File.ReadAllText(f.Pointer), Does.Contain("OneDrive"), "The pointer names it");
        f.Create();
        Assert.That(Directory.GetDirectories(Path.Combine(onedrive, "Machines")).Length, Is.EqualTo(1), "No machine folders made");

        AppFolders next = Folders();
        Assert.That(next.Home, Is.EqualTo(onedrive), "The next start follows the pointer");
        Assert.That(next.Themes, Is.EqualTo(Path.Combine(onedrive, "Themes")));

        File.Delete(next.Pointer);
        Directory.CreateDirectory(Path.Combine(_root, "Local", "RetroTest"));
        File.WriteAllText(Path.Combine(_root, "Local", "RetroTest", "home.json"), "{\"home\":\"" + onedrive.Replace("\\", "\\\\") + "\"}");
        AppFolders early = Folders();
        Assert.That(early.Home, Is.EqualTo(onedrive), "An earlier build's choice is kept");
        Assert.That(File.Exists(early.Pointer), Is.True, "and now sits in the fixed folder");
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

    /// <summary>
    /// What does not fit is not copied: the old place stays in use and the sizes are given; what fits is copied.
    /// </summary>
    [Test]
    public void CopyOld_ChecksTheFreeSpace()
    {
        long free = 10;
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), Path.Combine(_root, "Roaming"), _ => free);
        Directory.CreateDirectory(Path.Combine(f.Old!, "discs", "inner"));
        File.WriteAllText(Path.Combine(f.Old!, "discs", "a.img"), "123456");
        File.WriteAllText(Path.Combine(f.Old!, "discs", "inner", "b.img"), "7890123");

        CopyResult r = f.CopyOld("discs", f.Data);
        Assert.That(r.Outcome, Is.EqualTo(CopyOutcome.NotEnoughSpace));
        Assert.That(r.Needed, Is.EqualTo(13), "Every file in the folder is counted");
        Assert.That(r.Free, Is.EqualTo(10));
        Assert.That(r.UsePath, Is.EqualTo(Path.Combine(f.Old!, "discs")), "The old place stays in use");
        Assert.That(Directory.Exists(Path.Combine(f.Data, "discs")) || Directory.Exists(Path.Combine(f.Data, "discs.copying")), Is.False, "Nothing copied");

        free = 13;
        r = f.CopyOld("discs", f.Data);
        Assert.That(r.Outcome, Is.EqualTo(CopyOutcome.Copied));
        Assert.That(r.UsePath, Is.EqualTo(Path.Combine(f.Data, "discs")));
        Assert.That(File.ReadAllText(Path.Combine(f.Data, "discs", "inner", "b.img")), Is.EqualTo("7890123"));
        Assert.That(Directory.Exists(Path.Combine(f.Data, "discs.copying")), Is.False, "The side name is gone");

        // The real disk is read when no reader is given.
        Assert.That(new AppFolders("RetroTest", _root, _root, Path.Combine(_root, "Roaming")).CopyOld("discs", Path.Combine(_root, "real")).Outcome, Is.EqualTo(CopyOutcome.Copied));
    }

    /// <summary>
    /// A file in the new copy is held open straight after the copy, as a virus scanner or the search indexer may
    /// (BUGS.md B1, RetroCommander B6): the move still succeeds, because the copy goes straight to its place and is
    /// never renamed (Ronny, 2026-12-06).
    /// </summary>
    [Test]
    public void MoveHome_CopyHeldOpen_StillMoves()
    {
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null, _ => long.MaxValue);
        f.Create();
        File.WriteAllText(Path.Combine(f.Home, "notes.txt"), "kept");
        string big = Path.Combine(_root, "BigDrive", "RetroTest");
        List<FileStream> held = new List<FileStream>();
        f.Copied = copy => held.Add(new FileStream(Path.Combine(copy, "notes.txt"), FileMode.Open, FileAccess.Read, FileShare.Read));
        try
        {
            MoveResult r = f.MoveHome(big);
            Assert.That(r.Outcome, Is.EqualTo(MoveOutcome.Moved));
            Assert.That(f.Home, Is.EqualTo(big));
        }
        finally
        {
            for (int i = 0; i < held.Count; i++)
                held[i].Dispose();
        }

        Assert.That(File.ReadAllText(Path.Combine(big, "notes.txt")), Is.EqualTo("kept"));
        Assert.That(Directory.Exists(big + ".copying"), Is.False, "No side folder");
    }

    /// <summary>
    /// Home changes only after the pointer is written: when the pointer cannot be written (its side file held open),
    /// the move fails and Home still names the old folder (RetroCommander, 2026-12-09).
    /// </summary>
    [Test]
    public void MoveHome_PointerNotWritten_HomeUnchanged()
    {
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null, _ => long.MaxValue);
        f.Create();
        string old = f.Home;
        string big = Path.Combine(_root, "BigDrive", "RetroTest");
        FileStream? held = null;
        f.Copied = _ => held = new FileStream(f.Pointer + ".new", FileMode.Create, FileAccess.Write, FileShare.None);
        try
        {
            Assert.Throws<IOException>(() => f.MoveHome(big));
            Assert.That(f.Home, Is.EqualTo(old));
        }
        finally
        {
            held?.Dispose();
        }
    }

    /// <summary>
    /// The same for an old folder copied once: a file held open in the copy does not stop it; a copy cut off half-way
    /// (its mark left behind, as after a crash) is taken away and made again at the next start.
    /// </summary>
    [Test]
    public void CopyOld_CopyHeldOpen_StillCopies_AndHalfCopyRedone()
    {
        AppFolders f = Folders();
        Directory.CreateDirectory(Path.Combine(f.Old!, "discs"));
        File.WriteAllText(Path.Combine(f.Old!, "discs", "a.img"), "123456");
        List<FileStream> held = new List<FileStream>();
        f.Copied = copy => held.Add(new FileStream(Path.Combine(copy, "a.img"), FileMode.Open, FileAccess.Read, FileShare.Read));
        try
        {
            Assert.That(f.CopyOld("discs", f.Data).Outcome, Is.EqualTo(CopyOutcome.Copied));
        }
        finally
        {
            for (int i = 0; i < held.Count; i++)
                held[i].Dispose();
        }

        Assert.That(File.ReadAllText(Path.Combine(f.Data, "discs", "a.img")), Is.EqualTo("123456"));

        // A crash half-way: the folder is there but its mark says it is not finished.
        string half = Path.Combine(f.Data, "half");
        Directory.CreateDirectory(Path.Combine(f.Old!, "half"));
        File.WriteAllText(Path.Combine(f.Old!, "half", "b.img"), "7890");
        Directory.CreateDirectory(half);
        File.WriteAllText(half + ".copying", string.Empty);
        f.Copied = null;
        Assert.That(f.CopyOld("half", f.Data).Outcome, Is.EqualTo(CopyOutcome.Copied), "A half copy is made again");
        Assert.That(File.ReadAllText(Path.Combine(half, "b.img")), Is.EqualTo("7890"));
        Assert.That(File.Exists(half + ".copying"), Is.False, "The mark is gone when the copy is complete");
    }

    /// <summary>
    /// A home given for one run is the data root as it is (an existing folder is used in place, logs inside it), the
    /// user's pointer is neither read nor written, and the home cannot be changed.
    /// </summary>
    [Test]
    public void ForOneRun_UsesTheFolderAsItIs_AndNeverTouchesThePointer()
    {
        // The user's own setup: a pointer to a moved data root.
        AppFolders user = Folders();
        string moved = Path.Combine(_root, "Moved");
        Directory.CreateDirectory(moved);
        Assert.That(user.UseHome(moved), Is.Null);
        string pointerBefore = File.ReadAllText(user.Pointer);

        string given = Path.Combine(_root, "Given");
        Directory.CreateDirectory(Path.Combine(given, "Machines"));
        AppFolders run = AppFolders.ForOneRun("RetroTest", given);
        Assert.That(run.IsGivenForRun, Is.True);
        Assert.That(run.Home, Is.EqualTo(given));
        Assert.That(run.Machines, Is.EqualTo(Path.Combine(given, "Machines")));
        Assert.That(run.Logs, Is.EqualTo(Path.Combine(given, "Logs")));
        Assert.That(run.Create(), Is.True);
        Assert.That(File.Exists(Path.Combine(given, AppFolders.MarkerName)), Is.True, "the marker is written as for any home");
        Assert.That(File.Exists(Path.Combine(given, AppFolders.PointerName)), Is.False, "no pointer in the given folder");

        Assert.Throws<InvalidOperationException>(() => run.UseHome(moved));
        Assert.Throws<InvalidOperationException>(() => run.UseDefaultHome());
        Assert.Throws<InvalidOperationException>(() => run.MoveHome(Path.Combine(_root, "Elsewhere")));
        Assert.That(File.ReadAllText(user.Pointer), Is.EqualTo(pointerBefore), "the user's pointer is unchanged");
        Assert.That(run.Home, Is.EqualTo(given));
    }

    /// <summary>
    /// A given folder that is not there is missing, and nothing is made in its place.
    /// </summary>
    [Test]
    public void ForOneRun_MissingFolder_IsMissing_AndNothingIsMade()
    {
        string given = Path.Combine(_root, "NotThere");
        AppFolders run = AppFolders.ForOneRun("RetroTest", given);
        Assert.That(run.State, Is.EqualTo(HomeState.Missing));
        Assert.That(run.Create(), Is.False);
        Assert.Throws<ArgumentException>(() => AppFolders.ForOneRun("RetroTest", "relative"));
    }

    private AppFolders Folders()
    {
        return new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), Path.Combine(_root, "Roaming"));
    }
}

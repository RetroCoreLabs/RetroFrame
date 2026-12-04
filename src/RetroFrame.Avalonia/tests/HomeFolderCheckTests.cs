//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Storage;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The start-up question for a missing home folder: shown with no window to belong to, a wrong folder says why and
/// asks again, the right one is used; the default and Quit do what they say.
/// </summary>
public class HomeFolderCheckTests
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
    /// Choose, a wrong folder, the question again with why, then the right folder.
    /// </summary>
    [AvaloniaTest]
    public void Missing_ChooseWrongThenRight()
    {
        AppFolders f = Missing(out string moved);
        string wrong = Path.Combine(_root, "Wrong");
        Directory.CreateDirectory(wrong);
        File.WriteAllText(Path.Combine(wrong, "x.txt"), "x");
        string[] picks = { wrong, moved };
        int next = 0;
        Task<bool> run = HomeFolderCheck.ResolveMissingHomeAsync(f, _ => Task.FromResult<string?>(picks[next++]));

        DialogWindow first = Top();
        Assert.That(first.Heading, Does.Contain("missing"));
        Assert.That(first.Text, Does.Contain(moved));
        Assert.That(first.Press(HomeFolderCheck.ChooseButton), Is.True);
        DialogWindow again = Top();
        Assert.That(again.Text, Does.Contain("not a RetroTest folder"), "Says why, and asks again");
        Assert.That(again.Press(HomeFolderCheck.ChooseButton), Is.True);
        Dispatcher.UIThread.RunJobs();
        Assert.That(run.IsCompleted && run.Result, Is.True);
        Assert.That(f.Home, Is.EqualTo(moved));
        Assert.That(f.State, Is.EqualTo(HomeState.Moved));
    }

    /// <summary>
    /// The default folder is used, or Quit ends with false and changes nothing.
    /// </summary>
    [AvaloniaTest]
    public void Missing_DefaultOrQuit()
    {
        AppFolders f = Missing(out string moved);
        Directory.Move(moved, moved + "-off");
        Task<bool> run = HomeFolderCheck.ResolveMissingHomeAsync(f, _ => Task.FromResult<string?>(null));
        Assert.That(Top().Press(HomeFolderCheck.QuitButton), Is.True);
        Dispatcher.UIThread.RunJobs();
        Assert.That(run.IsCompleted && !run.Result, Is.True, "Quit");
        Assert.That(f.State, Is.EqualTo(HomeState.Missing), "Nothing changed");

        run = HomeFolderCheck.ResolveMissingHomeAsync(f, _ => Task.FromResult<string?>(null));
        Assert.That(Top().Press(HomeFolderCheck.DefaultButton), Is.True);
        Dispatcher.UIThread.RunJobs();
        Assert.That(run.IsCompleted && run.Result, Is.True);
        Assert.That(f.Home, Is.EqualTo(f.DefaultHome));

        // Unplugged, then plugged in again: Try again finds it.
        Directory.Delete(moved + "-off", recursive: true);
        f = Missing(out moved);
        Directory.Move(moved, moved + "-off");
        run = HomeFolderCheck.ResolveMissingHomeAsync(f, _ => Task.FromResult<string?>(null));
        Assert.That(Top().Press(HomeFolderCheck.TryAgainButton), Is.True);
        Assert.That(Top().Text, Does.Contain("still not there"));
        Directory.Move(moved + "-off", moved);
        Assert.That(Top().Press(HomeFolderCheck.TryAgainButton), Is.True);
        Dispatcher.UIThread.RunJobs();
        Assert.That(run.IsCompleted && run.Result, Is.True, "Found after plugging in");
        Assert.That(f.Home, Is.EqualTo(moved));

        Assert.That(HomeFolderCheck.ResolveMissingHomeAsync(f).Result, Is.True, "Nothing asked when the home is there");
        Assert.That(Dialogs.Open, Is.Empty);
    }

    // A home folder moved to a place that is then unplugged.
    private AppFolders Missing(out string moved)
    {
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null);
        f.Create();
        moved = Path.Combine(_root, "Big", "RetroTest");
        Assert.That(f.MoveHome(moved).Outcome, Is.EqualTo(MoveOutcome.Moved));
        Directory.Move(moved, moved + "-off");
        AppFolders gone = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null);
        Assert.That(gone.State, Is.EqualTo(HomeState.Missing));
        Directory.Move(moved + "-off", moved);
        return gone;
    }

    private static DialogWindow Top()
    {
        Dispatcher.UIThread.RunJobs();
        Assert.That(Dialogs.Open, Is.Not.Empty, "A question is open");
        return Dialogs.Open[Dialogs.Open.Count - 1];
    }
}

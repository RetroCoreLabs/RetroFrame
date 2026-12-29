//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Storage;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The Storage page: every folder with its path and measured size, and Move home folder, which says when it does not
/// fit and moves when it does.
/// </summary>
public class StorageSettingsTests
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
    /// Folders and sizes shown; a move that does not fit says so; one that fits moves and shows the new place.
    /// </summary>
    [AvaloniaTest]
    public void Page_ShowsAndMoves()
    {
        long free = 100;
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null, _ => free);
        f.Create();
        Directory.CreateDirectory(f.Machine("Sun 3"));
        File.WriteAllBytes(Path.Combine(f.Machine("Sun 3"), "disk.img"), new byte[3000]);
        string target = Path.Combine(_root, "Big", "RetroTest");
        StorageSettings page = new StorageSettings(f, _ => Task.FromResult<string?>(target));
        Window window = new Window { Width = 900, Height = 600, Content = page, Title = "RetroTest" };
        window.Show();
        try
        {
            Assert.That(Named<SelectableTextBlock>(window, "StoragePath_Machines").Text, Is.EqualTo(f.Machines));
            TextBlock size = Named<TextBlock>(window, "StorageSize_Machines");
            WaitFor(() => size.Text != "measuring...");
            Assert.That(size.Text, Is.EqualTo("2.9 KB"), "Measured");

            Button move = Named<Button>(window, "StorageMove");
            move.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            TextBlock result = Named<TextBlock>(window, "StorageResult");
            WaitFor(() => result.Text != null && result.Text.StartsWith("Not moved", StringComparison.Ordinal));
            Assert.That(result.Text, Does.Contain("only 100 bytes is free"));
            Assert.That(f.State, Is.EqualTo(HomeState.Default), "Still where it was");

            free = long.MaxValue;
            move.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitFor(() => result.Text != null && result.Text.StartsWith("Moved", StringComparison.Ordinal));
            Assert.That(f.Home, Is.EqualTo(target));
            Assert.That(Named<SelectableTextBlock>(window, "StoragePath_Machines").Text, Is.EqualTo(Path.Combine(target, "Machines")), "Shows the new place");
            Save(window, "storage-page");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// An app that names its folders gets those rows and no others; after a move they show the new place.
    /// </summary>
    [AvaloniaTest]
    public async Task Page_ListsOnlyTheFoldersTheAppNames()
    {
        AppFolders f = new AppFolders("RetroTest", Path.Combine(_root, "Home"), Path.Combine(_root, "Local"), null, _ => long.MaxValue);
        f.Create();
        StorageFolder[] mine = { new StorageFolder("Data folder", x => x.Home), new StorageFolder("Virus library", x => Path.Combine(x.Home, "VirusLibrary")) };
        StorageSettings page = new StorageSettings(f, null, mine);
        Window window = new Window { Width = 900, Height = 600, Content = page, Title = "RetroTest" };
        window.Show();
        try
        {
            Assert.That(Paths(window), Is.EqualTo(new[] { f.Home, Path.Combine(f.Home, "VirusLibrary") }));
            Assert.That(Directory.Exists(f.Machines), Is.False, "Not made by showing the page");

            string target = Path.Combine(_root, "Big", "RetroTest");
            await page.MoveAsync(target);
            Dispatcher.UIThread.RunJobs();
            Assert.That(Paths(window), Is.EqualTo(new[] { target, Path.Combine(target, "VirusLibrary") }));
        }
        finally
        {
            window.Close();
        }
    }

    private static List<string> Paths(Window window)
    {
        List<global::Avalonia.Visual> all = new List<global::Avalonia.Visual>(window.GetVisualDescendants());
        List<string> paths = new List<string>();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is SelectableTextBlock { Name: string name } text && name.StartsWith("StoragePath_", StringComparison.Ordinal))
                paths.Add(text.Text!);
        }

        return paths;
    }

    // Waits on the real thing, never a fixed sleep: measuring and moving run away from the screen's thread.
    private static void WaitFor(Func<bool> done)
    {
        Stopwatch clock = Stopwatch.StartNew();
        while (!done())
        {
            Assert.That(clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)), "Took too long");
            Dispatcher.UIThread.RunJobs();
            Task.Delay(10).Wait();
        }
    }

    private static T Named<T>(Window window, string name)
        where T : Control
    {
        List<global::Avalonia.Visual> all = new List<global::Avalonia.Visual>(window.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is T c && c.Name == name)
                return c;
        }

        throw new AssertionException("No " + typeof(T).Name + " named " + name);
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}

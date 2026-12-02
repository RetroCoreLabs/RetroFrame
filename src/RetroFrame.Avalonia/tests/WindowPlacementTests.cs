//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using RetroFrame.Avalonia.Controls;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The remembered window size and place: never below the minimum size, never on a monitor that is gone, and the
/// normal window's numbers are what is saved.
/// </summary>
[TestFixture]
public class WindowPlacementTests
{
    /// <summary>
    /// A saved size smaller than the minimum opens at the minimum; a place on no monitor opens centred.
    /// </summary>
    [AvaloniaTest]
    public void Apply_KeepsMinimumAndAMonitorThatExists()
    {
        Window window = new Window { MinWidth = 800, MinHeight = 500 };
        WindowPlacement placement = new WindowPlacement { X = -50000, Y = -50000, Width = 300, Height = 900 };
        placement.Apply(window);
        Assert.That(window.Width, Is.EqualTo(800), "Never smaller than the minimum width");
        Assert.That(window.Height, Is.EqualTo(900));
        Assert.That(window.WindowStartupLocation, Is.EqualTo(WindowStartupLocation.CenterScreen), "A place on no monitor is not used");
    }

    /// <summary>
    /// Closing the window hands the app the window's size, and that it was maximised.
    /// </summary>
    [AvaloniaTest]
    public void Close_SavesSizeAndMaximised()
    {
        Window window = new Window { Width = 1000, Height = 700 };
        WindowPlacement placement = new WindowPlacement();
        WindowPlacement? saved = null;
        placement.Track(window, p => saved = p);
        window.Show();
        window.Width = 1100;
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.WindowState = WindowState.Maximized;
        window.Close();
        Assert.That(saved, Is.Not.Null, "Closing saves");
        Assert.That(saved!.Maximized, Is.True);
        Assert.That(saved.Width, Is.EqualTo(1100), "The normal window's width is kept");
    }
}

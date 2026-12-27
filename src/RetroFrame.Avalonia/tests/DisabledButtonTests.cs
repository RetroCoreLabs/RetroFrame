//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using NUnit.Framework;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// A button that cannot be used looks different from one that can, whatever kind of button it is.
/// </summary>
[TestFixture]
public class DisabledButtonTests
{
    /// <summary>
    /// The picture of the button changes when it is switched off.
    /// </summary>
    /// <param name="classes">
    /// The style classes of the button.
    /// </param>
    /// <param name="theme">
    /// The theme it is drawn in.
    /// </param>
    [AvaloniaTest]
    public void ADisabledButton_IsDrawnDifferently(
        [Values("", "accent", "danger", "key-command", "key-command danger")] string classes,
        [Values("RetroDark", "Light")] string theme)
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply(theme, persist: false);
        Button button = new Button { Content = Words(classes.StartsWith("key-command", StringComparison.Ordinal)) };
        if (classes.Length > 0)
        {
            button.Classes.AddRange(classes.Split(' '));
        }

        Window window = new Window { Width = 160, Height = 60, Content = button };
        try
        {
            window.Show();
            byte[] usable = Picture(window);
            button.IsEnabled = false;
            Assert.That(Picture(window), Is.Not.EqualTo(usable));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Apply(before, persist: false);
        }
    }

    private static object Words(bool key)
    {
        if (!key)
        {
            return "Delete";
        }

        StackPanel row = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal };
        Border cap = new Border { Child = new TextBlock { Text = "F8" } };
        cap.Classes.Add("key-cap");
        TextBlock label = new TextBlock { Text = "Delete" };
        label.Classes.Add("key-label");
        row.Children.Add(cap);
        row.Children.Add(label);
        return row;
    }

    private static byte[] Picture(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        using WriteableBitmap frame = window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        byte[] copy = new byte[pixels.RowBytes * pixels.Size.Height];
        Marshal.Copy(pixels.Address, copy, 0, copy.Length);
        return copy;
    }
}

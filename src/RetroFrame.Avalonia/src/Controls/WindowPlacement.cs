//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// Where a window was and how big it was: remembered between runs so it opens where it was left.
/// </summary>
/// <remarks>
/// <para><b>Why</b></para>
/// The UI style guide asks every window to open with its last size, place and monitor, and never smaller than its
/// minimum size. The app keeps an instance of this class in its own settings file and calls
/// <see cref="Track"/> once; this class only reads and applies the numbers.
/// <para><b>Rules</b></para>
/// Rules followed:
///  - The size and place kept are the ones of the normal (not maximised) window, so un-maximising after a start goes
///    back to them.
///  - A place that is on no monitor any more (a screen was unplugged) is not used; the window is centred on the main
///    monitor instead, so it can never open out of sight.
///  - The size is never smaller than the window's minimum size, and never larger than the monitor's work area.
/// </remarks>
public sealed class WindowPlacement
{
    /// <summary>
    /// Called when the numbers changed and the app should save them.
    /// </summary>
    public delegate void PlacementChanged(WindowPlacement placement);

    /// <summary>
    /// Gets or sets the left edge in screen pixels, or null when never saved.
    /// </summary>
    public int? X { get; set; }

    /// <summary>
    /// Gets or sets the top edge in screen pixels, or null when never saved.
    /// </summary>
    public int? Y { get; set; }

    /// <summary>
    /// Gets or sets the width in window units, or 0 when never saved.
    /// </summary>
    public double Width { get; set; }

    /// <summary>
    /// Gets or sets the height in window units, or 0 when never saved.
    /// </summary>
    public double Height { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the window was maximised when it closed.
    /// </summary>
    public bool Maximized { get; set; }

    /// <summary>
    /// Puts the remembered size and place on <paramref name="window"/> before it shows, then keeps the numbers up to
    /// date and calls <paramref name="save"/> when the window closes.
    /// </summary>
    /// <param name="window">
    /// The window, not shown yet.
    /// </param>
    /// <param name="save">
    /// Saves the numbers in the app's settings file.
    /// </param>
    public void Track(Window window, PlacementChanged save)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(save);
        Apply(window);
        window.PositionChanged += (_, _) => Remember(window);
        window.Resized += (_, _) => Remember(window);
        window.Closing += (_, _) =>
        {
            Remember(window);
            Maximized = window.WindowState == WindowState.Maximized;
            save(this);
        };
    }

    /// <summary>
    /// Puts the remembered size and place on <paramref name="window"/>, checked against the monitors there are now.
    /// </summary>
    /// <param name="window">
    /// The window, not shown yet.
    /// </param>
    public void Apply(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (Width > 0 && Height > 0)
        {
            window.Width = Math.Max(Width, window.MinWidth);
            window.Height = Math.Max(Height, window.MinHeight);
        }

        Screen? screen = X.HasValue && Y.HasValue ? window.Screens.ScreenFromPoint(new PixelPoint(X.Value, Y.Value)) : null;
        if (screen != null)
        {
            PixelRect area = screen.WorkingArea;
            double scale = screen.Scaling;
            window.Width = Math.Min(window.Width, area.Width / scale);
            window.Height = Math.Min(window.Height, area.Height / scale);
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Position = new PixelPoint(X!.Value, Y!.Value);
        }
        else
        {
            // Never saved, or the monitor it was on is gone.
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        if (Maximized)
            window.WindowState = WindowState.Maximized;
    }

    // Keeps the normal window's numbers; a maximised or minimised window's numbers are not the ones to come back to.
    private void Remember(Window window)
    {
        if (window.WindowState != WindowState.Normal)
            return;
        X = window.Position.X;
        Y = window.Position.Y;
        Width = window.Width;
        Height = window.Height;
    }
}

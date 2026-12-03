//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The parts that listen to the theme manager, which lives for ever, are let go when nothing else holds them: built
/// and never shown, or shown and closed. Otherwise every closed window would stay in memory.
/// </summary>
[TestFixture]
public class ReleaseTests
{
    /// <summary>
    /// Built and never shown, then dropped: each part is collected.
    /// </summary>
    [AvaloniaTest]
    public void NeverShown_IsLetGo()
    {
        List<WeakReference> parts = MakeParts(show: false);
        Collect();
        Assert.That(Alive(parts), Is.Empty);
    }

    /// <summary>
    /// Shown in a window that is then closed: each part is collected.
    /// </summary>
    [AvaloniaTest]
    public void ShownAndClosed_IsLetGo()
    {
        List<WeakReference> parts = MakeParts(show: true);
        Collect();
        Assert.That(Alive(parts), Is.Empty);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> MakeParts(bool show)
    {
        Control[] made =
        {
            new ThemeChoices(), new ThemePickerButton(), new SettingsTab(), new ColouredIconsCheckBox(),
            new ItemTile { Kind = ItemKind.Tnfs }, new SideNavGroup { Text = "Group", Picture = "\u2B50" },
            new SideNavItem { Text = "Row", Kind = ItemKind.Econet }, new SideMenu(), new AppFrame(),
        };
        List<WeakReference> parts = new List<WeakReference>();
        for (int i = 0; i < made.Length; i++)
        {
            parts.Add(new WeakReference(made[i]));
            if (!show)
                continue;
            Window window = new Window { Content = made[i] };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }

        // The window closed last stays held by Avalonia's headless platform, whatever is in it (a plain Border and
        // Button too, measured 2026-12-03), so an empty window is the last one.
        if (show)
        {
            Window last = new Window();
            last.Show();
            last.Close();
        }

        // Something else that changes the theme, so a handler left behind would be called and seen.
        ThemeManager.Instance.SetColouredIcons(ThemeManager.Instance.ColouredIcons, persist: false);
        return parts;
    }

    private static void Collect()
    {
        Dispatcher.UIThread.RunJobs();
        for (int i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    private static List<string> Alive(List<WeakReference> parts)
    {
        List<string> alive = new List<string>();
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].Target is object o)
                alive.Add(o.GetType().Name);
        }

        return alive;
    }
}

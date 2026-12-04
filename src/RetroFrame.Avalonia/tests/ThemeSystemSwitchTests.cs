//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Reflection;
using Avalonia;
using Avalonia.Headless.NUnit;
using Avalonia.Platform;
using NUnit.Framework;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// A Windows switch between light and dark refreshes the theme once, even when the theme manager was started twice
/// (once before a missing home folder is settled, then with the saved choice). Closes BUGS.md B1.
/// </summary>
public class ThemeSystemSwitchTests
{
    /// <summary>
    /// Started twice, one switch, one refresh.
    /// </summary>
    [AvaloniaTest]
    public void StartedTwice_OneSwitchRefreshesOnce()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        themes.Initialize(Application.Current!, null, null);
        int refreshes = 0;
        ThemeManager.ThemeApplied count = _ => refreshes++;
        themes.Applied += count;
        try
        {
            RaiseSystemSwitch();
            Assert.That(refreshes, Is.EqualTo(1), "One refresh per switch");
        }
        finally
        {
            themes.Applied -= count;
        }
    }

    // Acts out Windows switching between light and dark: the test platform's settings raise the same event the real
    // platform raises. Reached by reflection, as the platform keeps the raise method to itself.
    private static void RaiseSystemSwitch()
    {
        IPlatformSettings settings = Application.Current!.PlatformSettings!;
        MethodInfo? raise = null;
        for (Type? t = settings.GetType(); t != null && raise == null; t = t.BaseType)
            raise = t.GetMethod("OnColorValuesChanged", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(raise, Is.Not.Null, "The test platform has no way to act out the switch: " + settings.GetType().FullName);
        raise!.Invoke(settings, new object[] { settings.GetColorValues() });
    }
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Styling;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// Every theme is complete, readable, and re-colours an open window when picked (UI style guide section 9).
/// </summary>
[TestFixture]
public class ThemeTests
{
    /// <summary>
    /// Every theme publishes every colour role, so no window falls back to a colour from another theme.
    /// </summary>
    [Test]
    public void EveryTheme_HasEveryKey()
    {
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        for (int i = 0; i < themes.Count; i++)
        {
            ResourceDictionary rd = ThemeManager.BuildBrushDictionary(themes[i].Palette);
            for (int k = 0; k < ThemeKeys.All.Length; k++)
                Assert.That(rd.ContainsKey(ThemeKeys.All[k]), Is.True, themes[i].Id + " has no " + ThemeKeys.All[k]);
        }
    }

    /// <summary>
    /// Text is at least 4.5:1 against what it stands on, in every theme, including small grey labels and the
    /// coloured status lights on the bottom row. The "off" light colour is the one allowed exception and is not checked.
    /// </summary>
    [Test]
    public void EveryTheme_TextIsReadable()
    {
        List<string> low = new List<string>();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        for (int i = 0; i < themes.Count; i++)
        {
            List<string> found = Contrast.Problems(themes[i].Palette);
            for (int f = 0; f < found.Count; f++)
                low.Add(themes[i].Id + ": " + found[f]);
        }

        Assert.That(low, Is.Empty, "Text below 4.5:1:" + System.Environment.NewLine + string.Join(System.Environment.NewLine, low));
    }

    /// <summary>
    /// Picking a theme re-colours a window that is already open, because every colour is a dynamic resource.
    /// </summary>
    [AvaloniaTest]
    public void PickingATheme_RecoloursAnOpenWindow()
    {
        ThemeManager themes = ThemeManager.Instance;
        string before = themes.CurrentId;
        TextBlock text = new TextBlock { Text = "x" };
        text[!TextBlock.ForegroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(ThemeKeys.Text);
        Window window = new Window { Content = text };
        window.Show();
        try
        {
            Assert.That(themes.Apply("Light", persist: false), Is.True);
            Assert.That(((ISolidColorBrush)text.Foreground!).Color, Is.EqualTo(Color.Parse(themes.Find("Light")!.Palette.Text)));

            Assert.That(themes.Apply("Nord", persist: false), Is.True);
            Assert.That(((ISolidColorBrush)text.Foreground!).Color, Is.EqualTo(Color.Parse(themes.Find("Nord")!.Palette.Text)));
        }
        finally
        {
            window.Close();
            themes.Apply(before, persist: false);
        }
    }

    /// <summary>
    /// "Follow Windows" uses the theme chosen in the column that matches the operating system (headless has no dark
    /// setting, so the light column); an unknown id changes nothing.
    /// </summary>
    /// <remarks>
    /// Before the two-column picker (2026-12-02) Follow Windows handed Avalonia its default variant; now it always
    /// puts a real theme on screen, so the column's choice (for example Solarized Dark) is what Windows dark shows.
    /// </remarks>
    [AvaloniaTest]
    public void FollowWindows_AndUnknownIds()
    {
        ThemeManager themes = ThemeManager.Instance;
        string before = themes.CurrentId;
        try
        {
            Assert.That(themes.Apply(ThemeManager.FollowWindowsId, persist: false), Is.True);
            Assert.That(Application.Current!.RequestedThemeVariant, Is.EqualTo(themes.Find(themes.LightThemeId)!.Variant));
            Assert.That(themes.IsFollowingWindows, Is.True);

            Assert.That(themes.Apply("NoSuchTheme", persist: false), Is.False);
            Assert.That(themes.CurrentId, Is.EqualTo(ThemeManager.FollowWindowsId));
        }
        finally
        {
            themes.Apply(before, persist: false);
        }
    }

    /// <summary>
    /// Follow Windows has a light and a dark theme to use: the plain Light and Dark variants are both registered.
    /// </summary>
    [Test]
    public void FollowWindows_HasALightAndADarkTheme()
    {
        bool light = false;
        bool dark = false;
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        for (int i = 0; i < themes.Count; i++)
        {
            light |= themes[i].Variant == ThemeVariant.Light;
            dark |= themes[i].Variant == ThemeVariant.Dark;
        }

        Assert.That(light && dark, Is.True);
    }
}

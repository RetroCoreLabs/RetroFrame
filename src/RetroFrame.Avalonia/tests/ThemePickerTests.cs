//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The theme picker of UI style guide section 9: a mode and one chosen theme per column, and the pop-up that
/// shows and changes them.
/// </summary>
[TestFixture]
public class ThemePickerTests
{
    private string _before = string.Empty;

    /// <summary>
    /// Remembers the choice before each test.
    /// </summary>
    [SetUp]
    public void Remember()
    {
        _before = ThemeManager.Instance.SavedChoice;
    }

    /// <summary>
    /// Puts the choice back after each test, so tests do not depend on each other.
    /// </summary>
    [TearDown]
    public void PutBack()
    {
        ThemeManager.Instance.Initialize(Application.Current!, _before, null);
    }

    /// <summary>
    /// Each column keeps its own choice; the mode picks which one is in use.
    /// </summary>
    [AvaloniaTest]
    public void EachColumnKeepsItsChoice()
    {
        ThemeManager tm = ThemeManager.Instance;
        tm.SetMode(ThemeMode.Dark, persist: false);
        tm.SetTheme("Nord", persist: false);
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Nord"));

        tm.SetMode(ThemeMode.Light, persist: false);
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Light"));
        Assert.That(tm.DarkThemeId, Is.EqualTo("Nord"), "The dark column keeps Nord while light is in use");

        tm.SetMode(ThemeMode.Dark, persist: false);
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Nord"));
    }

    /// <summary>
    /// In Light or Dark mode, picking a theme in the other column switches to it; in Follow Windows it does not.
    /// </summary>
    [AvaloniaTest]
    public void PickingInTheOtherColumn()
    {
        ThemeManager tm = ThemeManager.Instance;
        tm.SetMode(ThemeMode.Light, persist: false);
        tm.SetTheme("SolarizedDark", persist: false);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark));
        Assert.That(tm.ActiveThemeId, Is.EqualTo("SolarizedDark"));

        tm.SetMode(ThemeMode.FollowWindows, persist: false);
        tm.SetTheme("Synthwave", persist: false);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.FollowWindows));
        Assert.That(tm.DarkThemeId, Is.EqualTo("Synthwave"));
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Light"), "Headless has no dark Windows, so the light column is in use");
    }

    /// <summary>
    /// The saved line comes back as it was, and a single theme id saved by an older version still works.
    /// </summary>
    [AvaloniaTest]
    public void SavedChoice_ComesBack()
    {
        ThemeManager tm = ThemeManager.Instance;
        string saved = string.Empty;
        tm.Initialize(Application.Current!, null, s => saved = s);
        tm.SetTheme("AmberCrt");
        tm.SetMode(ThemeMode.Dark);
        Assert.That(saved, Is.EqualTo("Dark;Light;AmberCrt"));

        tm.Initialize(Application.Current!, saved, null);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark));
        Assert.That(tm.ActiveThemeId, Is.EqualTo("AmberCrt"));

        tm.Initialize(Application.Current!, "Nord", null);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark), "An old single id: that theme, in its own mode");
        Assert.That(tm.DarkThemeId, Is.EqualTo("Nord"));

        tm.Initialize(Application.Current!, "nonsense;;", null);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.FollowWindows), "Anything unreadable starts as the first run");
    }

    /// <summary>
    /// The button opens the pop-up, a click on a name applies it and leaves the pop-up open, the mode buttons show
    /// the mode, and Esc closes it. Pictures are saved in theme-picker for a person to look at.
    /// </summary>
    [AvaloniaTest]
    public void Picker_OpensPicksAndCloses()
    {
        ThemeManager tm = ThemeManager.Instance;
        tm.SetMode(ThemeMode.Light, persist: false);
        ThemePickerButton picker = new ThemePickerButton { VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom };
        Window window = new Window { Width = 600, Height = 520, Content = picker };
        window.Show();
        try
        {
            picker.Open();
            Dispatcher.UIThread.RunJobs();
            Assert.That(picker.IsOpen, Is.True);
            Border panel = FindInPopup<Border>(window, "ThemePickerPanel");
            Assert.That(panel.Bounds.Width, Is.EqualTo(420), "The pop-up is 420 wide");
            Assert.That(FindInPopup<Button>(window, "ModeLight").Classes.Contains("chosen"), Is.True);
            Save(window, "picker-light");

            Click(FindInPopup<Button>(window, "Theme_Nord"));
            Assert.That(tm.ActiveThemeId, Is.EqualTo("Nord"));
            Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark));
            Assert.That(picker.IsOpen, Is.True, "The pop-up stays open to try several");
            Assert.That(FindInPopup<Button>(window, "ModeDark").Classes.Contains("chosen"), Is.True);
            Assert.That(FindInPopup<Button>(window, "Theme_Nord").Classes.Contains("chosen"), Is.True);
            Save(window, "picker-nord");

            Click(FindInPopup<Button>(window, "ModeFollow"));
            Assert.That(tm.Mode, Is.EqualTo(ThemeMode.FollowWindows));

            panel.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
            Dispatcher.UIThread.RunJobs();
            Assert.That(picker.IsOpen, Is.False, "Esc closes the pop-up");
        }
        finally
        {
            window.Close();
        }
    }

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        // Headless draws a pop-up in the window's top layer, so the window's picture shows it; on a desktop it is
        // its own surface. Either way the picture is taken of the top level the pop-up is in.
        TopLevel? root = TopLevel.GetTopLevel(FindInPopup<Border>(window, "ThemePickerPanel"));
        Assert.That(root, Is.Not.Null, "No pop-up is open");
        WriteableBitmap? frame = root!.CaptureRenderedFrame();
        Assert.That(frame, Is.Not.Null);
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "theme-picker");
        Directory.CreateDirectory(folder);
        frame!.Save(Path.Combine(folder, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static T FindInPopup<T>(Window window, string name)
        where T : Control
    {
        using IEnumerator<Visual> e = window.GetVisualDescendants().GetEnumerator();
        while (e.MoveNext())
        {
            if (e.Current is Popup popup && popup.Child != null)
            {
                if (popup.Child is T self && self.Name == name)
                    return self;
                using IEnumerator<Visual> inner = popup.Child.GetVisualDescendants().GetEnumerator();
                while (inner.MoveNext())
                {
                    if (inner.Current is T control && control.Name == name)
                        return control;
                }
            }
        }

        Assert.Fail(name + " is not in the theme picker");
        return null!;
    }
}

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
    /// Picking a theme always shows it, whatever the mode was; in Follow Windows that ends following Windows (Ronny,
    /// 2026-12-29: until then the theme was only kept for later there, so the click seemed to do nothing).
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
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark));
        Assert.That(tm.DarkThemeId, Is.EqualTo("Synthwave"));
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Synthwave"), "Shown at once, although Windows counts as light here");

        tm.SetMode(ThemeMode.FollowWindows, persist: false);
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Light"), "Following Windows again uses the light column");
        Assert.That(tm.DarkThemeId, Is.EqualTo("Synthwave"), "and the dark column keeps its choice");
        tm.SetTheme("Fog", persist: false);
        Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Light), "A light theme ends following Windows too");
        Assert.That(tm.ActiveThemeId, Is.EqualTo("Fog"));
    }

    /// <summary>
    /// A click on any theme's tile shows that theme at once, starting each time from Follow Windows, the mode of a
    /// first run.
    /// </summary>
    [AvaloniaTest]
    public void EveryTile_ShowsItsTheme_FromFollowWindows()
    {
        ThemeManager tm = ThemeManager.Instance;
        ThemePickerButton picker = new ThemePickerButton { VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom };
        Window window = new Window { Width = 600, Height = 520, Content = picker };
        window.Show();
        try
        {
            picker.Open();
            Dispatcher.UIThread.RunJobs();
            Assert.That(tm.Themes.Count, Is.GreaterThan(0));
            Assert.Multiple(() =>
            {
                for (int i = 0; i < tm.Themes.Count; i++)
                {
                    ThemeDefinition theme = tm.Themes[i];
                    tm.SetMode(ThemeMode.FollowWindows, persist: false);
                    Click(FindInPopup<Button>(window, theme.IsLight ? "LightThemes" : "DarkThemes"));
                    Click(FindInPopup<Button>(window, "Theme_" + theme.Id));
                    Assert.That(tm.ActiveThemeId, Is.EqualTo(theme.Id));
                    Assert.That(tm.Mode, Is.EqualTo(theme.IsLight ? ThemeMode.Light : ThemeMode.Dark), theme.Id);
                }
            });
        }
        finally
        {
            window.Close();
        }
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

            Assert.That(FindInPopup<Button>(window, "LightThemes").Classes.Contains("chosen"), Is.True, "Opens on the list in use");
            Click(FindInPopup<Button>(window, "DarkThemes"));
            Click(FindInPopup<Button>(window, "Theme_Nord"));
            Assert.That(tm.ActiveThemeId, Is.EqualTo("Nord"));
            Assert.That(tm.Mode, Is.EqualTo(ThemeMode.Dark));
            Assert.That(picker.IsOpen, Is.True, "The pop-up stays open to try several");
            Assert.That(FindInPopup<Button>(window, "ModeDark").Classes.Contains("chosen"), Is.True);
            Assert.That(FindInPopup<Button>(window, "Theme_Nord").Classes.Contains("chosen"), Is.True);
            Save(window, "picker-nord");

            // A theme chosen elsewhere (a command, another picker) moves the switch to that theme's list.
            tm.SetTheme("Light", persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(FindInPopup<Button>(window, "LightThemes").Classes.Contains("chosen"), Is.True, "Follows a light theme chosen by command");
            tm.SetTheme("Nord", persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(FindInPopup<Button>(window, "DarkThemes").Classes.Contains("chosen"), Is.True, "Follows a dark theme chosen by command");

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

    /// <summary>
    /// The tiles sit in their groups with counts; folding a group hides its tiles and is remembered by a new picker;
    /// "+ New theme" asks the app for the editor and closes the pop-up; the arrow keys move between tiles.
    /// </summary>
    [AvaloniaTest]
    public void Tiles_GroupsFoldNewThemeAndKeys()
    {
        ThemeManager tm = ThemeManager.Instance;
        tm.SetMode(ThemeMode.Dark, persist: false);
        tm.SetGroupFolded(ThemeGroups.Retro, false, persist: false);
        ThemePickerButton picker = new ThemePickerButton { VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom };
        int asked = 0;
        picker.EditThemesRequested += () => asked++;
        Window window = new Window { Width = 600, Height = 720, Content = picker };
        window.Show();
        try
        {
            picker.Open();
            Dispatcher.UIThread.RunJobs();
            Assert.That(FindInPopup<Button>(window, "DarkThemes").Classes.Contains("chosen"), Is.True, "Opens on the dark list in Dark mode");
            WrapPanel retro = FindInPopup<WrapPanel>(window, "Tiles_Retro");
            Assert.That(retro.Children.Contains(FindInPopup<Button>(window, "Theme_Teletext")), Is.True, "Teletext is Retro");
            Assert.That(FindInPopup<WrapPanel>(window, "Tiles_Modern").Children.Contains(FindInPopup<Button>(window, "Theme_Nord")), Is.True, "Nord is Modern");
            Assert.That(FindInPopup<WrapPanel>(window, "Tiles_Accessible").Children.Contains(FindInPopup<Button>(window, "Theme_HighContrast")), Is.True);
            Assert.That(FindInPopup<TextBlock>(window, "Count_Retro").Text, Is.EqualTo(retro.Children.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));

            Click(FindInPopup<Button>(window, "Group_Retro"));
            Assert.That(retro.IsVisible, Is.False, "Folded");
            Assert.That(tm.IsGroupFolded(ThemeGroups.Retro), Is.True, "Remembered");
            Assert.That(tm.SavedChoice, Does.Contain("Folded=Retro"), "Saved with the choice");

            Control first = FindInPopup<Button>(window, "Theme_" + ((Control)FindInPopup<WrapPanel>(window, "Tiles_Modern").Children[0]).Name!.Substring(6));
            first.Focus();
            first.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right, Source = first });
            Assert.That(FindInPopup<WrapPanel>(window, "Tiles_Modern").Children[1].IsFocused, Is.True, "Right moves to the next tile");

            Click(FindInPopup<Button>(window, "NewThemeTile"));
            Assert.That(asked, Is.EqualTo(1), "+ New theme asks for the editor");
            Assert.That(picker.IsOpen, Is.False, "and the pop-up closes");

            ThemeChoices again = new ThemeChoices();
            Window second = new Window { Width = 500, Height = 700, Content = again };
            second.Show();
            Dispatcher.UIThread.RunJobs();
            Control? folded = null;
            System.Collections.Generic.List<global::Avalonia.Visual> all = new System.Collections.Generic.List<global::Avalonia.Visual>(global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(second));
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] is WrapPanel w && w.Name == "Tiles_Retro")
                    folded = w;
            }

            Assert.That(folded, Is.Not.Null);
            Assert.That(folded!.IsVisible, Is.False, "A new picker keeps the group folded");
            second.Close();
        }
        finally
        {
            tm.SetGroupFolded(ThemeGroups.Retro, false, persist: false);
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

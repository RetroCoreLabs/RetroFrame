//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The ready-made settings page (UI style guide sections 4 and 14).
/// </summary>
[TestFixture]
public class SettingsTabTests
{
    /// <summary>
    /// A section with a table gets the page's whole width and height; the next one is a column again.
    /// </summary>
    [AvaloniaTest]
    public void AFillSection_TakesTheWholePage()
    {
        Border table = new Border();
        Border fields = new Border { Height = 20 };
        SettingsTab tab = new SettingsTab();
        tab.Sections.Add(new SettingsSection { Title = "Routes", Content = table, Fill = true });
        tab.Sections.Add(new SettingsSection { Title = "Timers", Content = fields });
        Window window = new Window { Width = 1600, Height = 900, Content = tab };
        try
        {
            window.Show();
            tab.SelectedSection = "Routes";
            Dispatcher.UIThread.RunJobs();
            Assert.That(table.Bounds.Width, Is.GreaterThan(1200));
            Assert.That(table.Bounds.Height, Is.GreaterThan(700));

            tab.SelectedSection = "Timers";
            Dispatcher.UIThread.RunJobs();
            Assert.That(fields.Bounds.Width, Is.LessThan(736).And.GreaterThan(0));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Appearance is first and About last, whatever the app adds; picking a section shows it.
    /// </summary>
    [AvaloniaTest]
    public void Sections_AppearanceFirstAboutLast()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        TextBlock mine = new TextBlock { Text = "The serial ports" };
        SettingsTab tab = new SettingsTab { About = "RetroTest 1.0" };
        Window window = Open(tab);
        try
        {
            tab.Sections.Add(new SettingsSection { Title = "Serial ports", Content = mine });
            tab.Sections.Add(new SettingsSection { Title = "Printing", Content = "Printer" });
            Dispatcher.UIThread.RunJobs();
            ListBox list = Named<ListBox>(window, "SettingsSections");
            List<string> titles = new List<string>();
            for (int i = 0; i < list.ItemCount; i++)
                titles.Add(list.Items[i]!.ToString()!);
            Assert.That(titles, Is.EqualTo(new[] { "Appearance", "Serial ports", "Printing", "About" }));
            Assert.That(list.SelectedIndex, Is.EqualTo(0));
            Assert.That(Has<ThemeChoices>(window), Is.True);
            Save(window, "settings-RetroDark");

            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.That(tab.SelectedSection, Is.EqualTo("Serial ports"));
            Assert.That(mine.IsEffectivelyVisible, Is.True);
            Assert.That(Has<ThemeChoices>(window), Is.False);

            tab.SelectedSection = SettingsTab.AboutTitle;
            Dispatcher.UIThread.RunJobs();
            Assert.That(list.SelectedIndex, Is.EqualTo(3));
            Assert.That(Named<SelectableTextBlock>(window, "SettingsAbout").Text, Is.EqualTo("RetroTest 1.0"));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// An About page takes the place of the plain text; its link opens the page, and a browser that does not start is
    /// said with the address. Without the page the text is back.
    /// </summary>
    /// <param name="theme">
    /// The theme it is drawn in.
    /// </param>
    [AvaloniaTest]
    [TestCase("Light")]
    [TestCase("RetroDark")]
    [TestCase("WorkbenchBlue")]
    public void AboutPage_ShowsVersionAndCredits(string theme)
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply(theme, persist: false);
        Uri link = new Uri("https://example.org/works/reader/");
        List<Uri> opened = new List<Uri>();
        bool works = true;
        AboutPage page = new AboutPage("RetroTest", "Version 1.0, built 2 January 2027", "Tests the parts every app has.", null, new[]
        {
            new AboutGroup("Thanks to", new[] { new AboutLine("The Reader", "The list of names, by A. Author.", link), new AboutLine("Everybody else") }),
        });
        page.OpenLink = u =>
        {
            opened.Add(u);
            return Task.FromResult(works);
        };
        SettingsTab tab = new SettingsTab { About = "RetroTest 1.0", AboutPage = page, SelectedSection = SettingsTab.AboutTitle };
        Window window = Open(tab);
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.That(Has<AboutPage>(window), Is.True);
            Assert.That(Named<SelectableTextBlock>(window, "AboutName").Text, Is.EqualTo("RetroTest"));
            Assert.That(Named<SelectableTextBlock>(window, "AboutVersion").Text, Does.Contain("1.0"));
            Save(window, "settings-about-" + theme);

            HyperlinkButton button = window.FindDescendantOfType<HyperlinkButton>()!;
            Assert.That(button.Content, Is.EqualTo("example.org/works/reader"));
            TextBlock failed = Named<TextBlock>(window, "AboutLinkFailed");
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(opened, Is.EqualTo(new[] { link }));
            Assert.That(failed.IsVisible, Is.False);

            works = false;
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(failed.IsVisible, Is.True);
            Assert.That(failed.Text, Does.Contain(link.AbsoluteUri));

            tab.AboutPage = null;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Named<SelectableTextBlock>(window, "SettingsAbout").Text, Is.EqualTo("RetroTest 1.0"));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// The buttons are there when there is something to save and run the app's commands; the restart bar and the error
    /// strip show their text, and Dismiss closes the strip.
    /// </summary>
    [AvaloniaTest]
    public void SaveCancelRestartAndError()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("Light", persist: false);
        SettingsTab tab = new SettingsTab();
        Window window = Open(tab);
        try
        {
            StackPanel buttons = Named<StackPanel>(window, "SettingsButtons");
            Assert.That(buttons.IsEffectivelyVisible, Is.False, "Nothing waits for Save");
            Count save = new Count();
            Count cancel = new Count();
            tab.SaveCommand = save;
            tab.CancelCommand = cancel;
            Dispatcher.UIThread.RunJobs();
            Assert.That(buttons.IsEffectivelyVisible, Is.True);
            Button saveButton = Named<Button>(window, "SettingsSave");
            Assert.That(saveButton.IsDefault, Is.True);
            Assert.That(Named<Button>(window, "SettingsCancel").IsCancel, Is.True);
            Assert.That(buttons.Children[0], Is.SameAs(saveButton), "Main action first");
            window.KeyPressQwerty(global::Avalonia.Input.PhysicalKey.Enter, global::Avalonia.Input.RawInputModifiers.None);
            window.KeyPressQwerty(global::Avalonia.Input.PhysicalKey.Escape, global::Avalonia.Input.RawInputModifiers.None);
            Assert.That(save.Times, Is.EqualTo(1), "Enter saves");
            Assert.That(cancel.Times, Is.EqualTo(1), "Esc cancels");

            Border restart = Named<Border>(window, "SettingsRestart");
            Border error = Named<Border>(window, "SettingsError");
            Assert.That(restart.IsVisible || error.IsVisible, Is.False);
            tab.RestartMessage = "Restart the machine to apply.";
            tab.ErrorMessage = "The settings were not saved: the disk is full.";
            Dispatcher.UIThread.RunJobs();
            Assert.That(restart.IsEffectivelyVisible && error.IsEffectivelyVisible, Is.True);
            Save(window, "settings-Light");
            Named<Button>(window, "SettingsDismiss").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.That(tab.ErrorMessage, Is.Null);
            Assert.That(error.IsVisible, Is.False);
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A click on a theme runs the app's own command when it gives one, and changes nothing by itself; the card
    /// starts 16 from the section list in a wide window.
    /// </summary>
    [AvaloniaTest]
    public void ThemeHookAndCardPlace()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        SettingsTab tab = new SettingsTab();
        string? picked = null;
        tab.ThemeChoices.PickTheme = id => picked = id;
        Window window = Open(tab);
        window.Width = 1280;
        Dispatcher.UIThread.RunJobs();
        try
        {
            Named<Button>(window, "Theme_Nord").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.That(picked, Is.EqualTo("Nord"));
            Assert.That(ThemeManager.Instance.ActiveThemeId, Is.EqualTo("RetroDark"), "The app decides");

            bool? icons = null;
            bool coloured = ThemeManager.Instance.ColouredIcons;
            tab.ColouredIconsBox.PickColouredIcons = on => icons = on;
            tab.ColouredIconsBox.IsChecked = !coloured;
            Assert.That(icons, Is.EqualTo(!coloured));
            Assert.That(ThemeManager.Instance.ColouredIcons, Is.EqualTo(coloured), "The app decides");
            Assert.That(tab.ColouredIconsBox.IsChecked, Is.EqualTo(coloured), "The box shows the setting as it is");

            ListBox list = Named<ListBox>(window, "SettingsSections");
            Border card = Named<TextBlock>(window, "SettingsTitle").FindAncestorOfType<Border>()!;
            double gap = card.TranslatePoint(default, window)!.Value.X - list.TranslatePoint(new Point(list.Bounds.Width, 0), window)!.Value.X;
            Assert.That(gap, Is.EqualTo(16).Within(0.5));
            Control light = Named<Control>(window, "LightThemes");
            Control dark = Named<Control>(window, "DarkThemes");
            Assert.That(dark.TranslatePoint(default, window)!.Value.X, Is.GreaterThan(light.TranslatePoint(default, window)!.Value.X), "The Light theme | Dark theme switch");

            // RetroTerm's B44: in its 800-wide window (with its own side panel) the card had about 250 and the theme lists
            // went past the card's right edge. This frame has no side panel, so 640 gives the card that little room.
            // The tiles wrap: no tile and no switch button may reach past the card.
            window.Width = 640;
            Dispatcher.UIThread.RunJobs();
            double cardRight = card.TranslatePoint(new Point(card.Bounds.Width, 0), window)!.Value.X;
            Assert.That(dark.TranslatePoint(new Point(dark.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "The switch fits");
            WrapPanel tiles = Named<WrapPanel>(window, "Tiles_Modern");
            for (int i = 0; i < tiles.Children.Count; i++)
            {
                Control tile = tiles.Children[i];
                Assert.That(tile.TranslatePoint(new Point(tile.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "Nothing cut off: " + tile.Name);
            }

            for (int c = 0; c < 2; c++)
            {
                Button choice = Named<Button>(window, c == 0 ? "TabLookTwoLines" : "TabLookCard");
                Assert.That(choice.TranslatePoint(new Point(choice.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "Tab style choice cut off: " + choice.Name + " at " + window.Width);
            }

            Save(window, "settings-narrow");

            // RetroTerm's B45: with about 108 for the card's content the third mode button was cut off.
            window.Width = 340;
            Dispatcher.UIThread.RunJobs();
            cardRight = card.TranslatePoint(new Point(card.Bounds.Width, 0), window)!.Value.X;
            Button follow = Named<Button>(window, "ModeFollow");
            Assert.That(follow.TranslatePoint(new Point(follow.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "The mode buttons wrap");

            // RetroTerm's smallest settings window (640 by 420, its own side panel): the card had 139. The tiles shrink
            // and the Light | Dark switch wraps, so neither reaches past the card.
            Assert.That(dark.TranslatePoint(new Point(dark.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "The switch fits when narrow");
            WrapPanel narrowTiles = Named<WrapPanel>(window, "Tiles_Modern");
            for (int i = 0; i < narrowTiles.Children.Count; i++)
            {
                Control tile = narrowTiles.Children[i];
                Assert.That(tile.TranslatePoint(new Point(tile.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "Tile cut off when narrow: " + tile.Name);
            }

            for (int c = 0; c < 2; c++)
            {
                Button choice = Named<Button>(window, c == 0 ? "TabLookTwoLines" : "TabLookCard");
                Assert.That(choice.TranslatePoint(new Point(choice.Bounds.Width, 0), window)!.Value.X, Is.LessThanOrEqualTo(cardRight), "Tab style choice cut off: " + choice.Name + " at " + window.Width);
            }

            Save(window, "settings-smallest");
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    private static Window Open(SettingsTab tab)
    {
        Window window = new Window { Width = 900, Height = 600, Content = new Border { Child = tab, Padding = new Thickness(24) } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static bool Has<T>(Visual under)
        where T : Visual => under.FindDescendantOfType<T>() != null;

    private static T Named<T>(Visual under, string name)
        where T : Control
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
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
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }

    private sealed class Count : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public int Times { get; private set; }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Times++;
    }
}

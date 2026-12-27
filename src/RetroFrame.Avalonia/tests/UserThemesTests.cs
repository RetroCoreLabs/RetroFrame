//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// User themes: made new or as a copy, colours changed live and saved, renamed, deleted, read back at start with bad
/// files skipped and named. Every test uses its own temporary themes folder.
/// </summary>
[TestFixture]
public class UserThemesTests
{
    private string _folder = string.Empty;
    private string _before = string.Empty;

    /// <summary>
    /// A fresh, empty themes folder, and the theme choice remembered.
    /// </summary>
    [SetUp]
    public void MakeFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "RetroFrameThemes-" + Guid.NewGuid().ToString("N"));
        _before = ThemeManager.Instance.SavedChoice;
        Assert.That(ThemeManager.Instance.LoadUserThemes(_folder), Is.Empty);
    }

    /// <summary>
    /// The user themes are taken away again, the choice put back, and the folder deleted.
    /// </summary>
    [TearDown]
    public void RemoveFolder()
    {
        string empty = Path.Combine(_folder, "empty");
        ThemeManager.Instance.LoadUserThemes(empty);
        if (Application.Current != null)
            ThemeManager.Instance.Initialize(Application.Current, _before, null);
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A new theme from scratch and a copy of Nord: each has its file and its place in the list, the event says so,
    /// and a copy of a dark theme is dark.
    /// </summary>
    [AvaloniaTest]
    public void Create_FromScratchAndAsACopy()
    {
        ThemeManager themes = ThemeManager.Instance;
        List<string> heard = new List<string>();
        ThemeManager.UserThemeChangedHandler listen = (id, change) => heard.Add(change + " " + id);
        themes.UserThemeChanged += listen;
        try
        {
            string mine = themes.CreateUserTheme("My Light", null, dark: false);
            string nord = themes.CreateUserTheme("My Nord", "Nord", dark: false);
            Assert.That(File.Exists(Path.Combine(_folder, "My Light.json")) && File.Exists(Path.Combine(_folder, "My Nord.json")), Is.True);
            Assert.That(themes.IsUserTheme(mine) && themes.IsUserTheme(nord), Is.True);
            Assert.That(themes.IsUserTheme("Nord"), Is.False);
            Assert.That(themes.Find(mine)!.IsLight, Is.True);
            Assert.That(themes.Find(nord)!.IsLight, Is.False, "A copy of a dark theme is dark");
            Assert.That(themes.GetColour(nord, "Window"), Is.EqualTo(themes.GetColour("Nord", "Window")));
            Assert.That(heard, Is.EqualTo(new[] { "Created " + mine, "Created " + nord }), "One event each");
            Assert.Throws<ArgumentException>(() => themes.CreateUserTheme("nord", null, true), "Names are not reused");
            Assert.Throws<ArgumentException>(() => themes.CreateUserTheme("a/b", null, true));
            Assert.Throws<InvalidOperationException>(() => themes.SetUserColour("Nord", "Window", "#000000"), "Built-in themes stay as they are");
        }
        finally
        {
            themes.UserThemeChanged -= listen;
        }
    }

    /// <summary>
    /// A colour changed in the theme in use shows at once and is in the file; the contrast check sees it.
    /// </summary>
    [AvaloniaTest]
    public void SetColour_LiveAndSaved()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty);
        string id = themes.CreateUserTheme("Night", "RetroDark", dark: true);
        Assert.That(themes.Apply(id, persist: false), Is.True);
        themes.SetUserColour(id, "Window", "#102030");
        Assert.That(Window(), Is.EqualTo(Color.Parse("#102030")), "Shown at once");
        Assert.That(File.ReadAllText(Path.Combine(_folder, "Night.json")), Does.Contain("#102030"));
        themes.SetUserColour(id, "Items.Blue", "#0000FF");
        Assert.That(themes.GetColour(id, "Items.Blue"), Is.EqualTo("#0000FF"));
        Assert.Throws<ArgumentException>(() => themes.SetUserColour(id, "Window", "blueish"));
        Assert.Throws<ArgumentException>(() => themes.SetUserColour(id, "NoSuchColour", "#000000"));
        Assert.That(ThemeManager.MayBeEmpty("TextMuted") && !ThemeManager.MayBeEmpty("Window"), Is.True);
        themes.SetUserColour(id, "TextMuted", string.Empty);
        Assert.Throws<ArgumentException>(() => themes.SetUserColour(id, "Window", string.Empty), "Only some colours may be left empty");

        Assert.That(Contrast.Problems(themes.Find(id)!.Palette), Is.Empty);
        themes.SetUserColour(id, "Text", "#102030");
        Assert.That(Contrast.Problems(themes.Find(id)!.Palette), Has.Some.StartsWith("Text on Window"), "The check sees the change");
    }

    /// <summary>
    /// A rename keeps the id and moves the file; deleting the theme in use falls back to the built-in one.
    /// </summary>
    [AvaloniaTest]
    public void RenameAndDelete()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty);
        string id = themes.CreateUserTheme("Old name", null, dark: true);
        themes.RenameUserTheme(id, "New name");
        Assert.That(themes.Find(id)!.DisplayName, Is.EqualTo("New name"));
        Assert.That(File.Exists(Path.Combine(_folder, "New name.json")), Is.True);
        Assert.That(File.Exists(Path.Combine(_folder, "Old name.json")), Is.False);
        Assert.Throws<ArgumentException>(() => themes.RenameUserTheme(id, "Nord"));

        Assert.That(themes.Apply(id, persist: false), Is.True);
        themes.DeleteUserTheme(id);
        Assert.That(themes.Find(id), Is.Null);
        Assert.That(File.Exists(Path.Combine(_folder, "New name.json")), Is.False);
        Assert.That(themes.DarkThemeId, Is.EqualTo(ThemeManager.DefaultDarkThemeId), "The built-in dark theme takes its place");
    }

    /// <summary>
    /// At start the good files are read and each bad one is skipped and named.
    /// </summary>
    [AvaloniaTest]
    public void Load_SkipsAndNamesBadFiles()
    {
        ThemeManager themes = ThemeManager.Instance;
        string id = themes.CreateUserTheme("Good", "Light", dark: false);
        File.WriteAllText(Path.Combine(_folder, "Broken.json"), "{ not json");
        string good = File.ReadAllText(Path.Combine(_folder, "Good.json"));
        File.WriteAllText(Path.Combine(_folder, "BadColour.json"), good.Replace(id, "User-bad00000").Replace("\"Good\"", "\"BadColour\"").Replace(themes.GetColour(id, "Window"), "blueish"));

        IReadOnlyList<string> skipped = themes.LoadUserThemes(_folder);
        Assert.That(themes.IsUserTheme(id), Is.True, "The good one is read back");
        Assert.That(skipped.Count, Is.EqualTo(2));
        Assert.That(skipped[0], Does.StartWith("BadColour.json: Window is not a colour"));
        Assert.That(skipped[1], Does.StartWith("Broken.json: "));
    }

    /// <summary>
    /// The editor in Settings, Appearance: a new theme through its pop-up shows in the lists and is put in use; a
    /// typed colour is saved and shown, a wrong one marked; the contrast check follows; rename and delete go through
    /// their pop-ups.
    /// </summary>
    [AvaloniaTest]
    public void Editor_MakeChangeRenameDelete()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty);
        SettingsTab tab = new SettingsTab();
        global::Avalonia.Controls.Window window = new global::Avalonia.Controls.Window { Width = 1000, Height = 900, Content = tab, Title = "RetroTest" };
        window.Show();
        try
        {
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            ThemeEditor editor = tab.ThemeEditor;
            Assert.That(editor.IsVisible, Is.True, "Shown when the app keeps a themes folder");
            Assert.That(Named<Grid>(window, "ThemeEditorColours").IsVisible, Is.False, "No colours before a theme is picked");

            Press(Named<Button>(window, "ThemeEditorNew"));
            DialogWindow ask = Top();
            ask.InputText = "Mine";
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(ask.Press("Create"), Is.True);
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            string id = editor.EditingId!;
            Assert.That(themes.IsUserTheme(id), Is.True);
            Assert.That(themes.ActiveThemeId, Is.EqualTo(id), "Put in use, so changes show at once");
            Assert.That(Find<Button>(window, "Theme_" + id), Is.Not.Null, "In the theme lists too");

            TextBox box = Named<TextBox>(window, "Colour_Window");
            box.Text = "#102030";
            box.Focus();
            window.KeyPressQwerty(global::Avalonia.Input.PhysicalKey.Enter, global::Avalonia.Input.RawInputModifiers.None);
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(themes.GetColour(id, "Window"), Is.EqualTo("#102030"));
            Assert.That(box.IsFocused, Is.True, "Enter keeps the place");
            Assert.That(Window(), Is.EqualTo(Color.Parse("#102030")), "Shown at once");
            Assert.That(Texts(Named<StackPanel>(window, "ThemeEditorProblems")), Does.Contain("Hard to read"), "The check follows the change");
            Save(window, "theme-editor");

            box.Text = "blueish";
            box.Focus();
            Assert.That(box.IsFocused, Is.True, "Typing goes into the box");
            window.KeyPressQwerty(global::Avalonia.Input.PhysicalKey.Enter, global::Avalonia.Input.RawInputModifiers.None);
            Assert.That(box.Classes.Contains("error"), Is.True);
            Assert.That(themes.GetColour(id, "Window"), Is.EqualTo("#102030"), "A wrong colour is not saved");

            Press(Named<Button>(window, "ThemeEditorRename"));
            ask = Top();
            ask.InputText = "Mine two";
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(ask.Press("Rename"), Is.True);
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(themes.Find(id)!.DisplayName, Is.EqualTo("Mine two"));
            Assert.That(editor.EditingId, Is.EqualTo(id), "Still the one being changed");

            Press(Named<Button>(window, "ThemeEditorDelete"));
            Assert.That(Top().Press("Delete"), Is.True);
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(themes.Find(id), Is.Null);
            Assert.That(editor.EditingId, Is.Null);
            Assert.That(Find<Button>(window, "Theme_" + id), Is.Null, "Gone from the lists");
        }
        finally
        {
            window.Close();
        }
    }

    private static void Press(Button b)
    {
        b.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private static DialogWindow Top()
    {
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.That(Dialogs.Open, Is.Not.Empty, "A pop-up is open");
        return Dialogs.Open[Dialogs.Open.Count - 1];
    }

    /// <summary>
    /// In a narrow card (160 wide, as a settings page at its smallest window size) nothing of the
    /// editor ends past the edge: the two list boxes, the buttons and every colour row fit, with a
    /// theme picked so the colours show. A list box with a MinWidth of 180 ran past a 139-wide card
    /// in RetroTerm (its BUGS.md B93, 27 December 2026).
    /// </summary>
    [AvaloniaTest]
    public void Editor_FitsANarrowCard()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        string id = themes.CreateUserTheme("A theme with a long name", "WorkbenchBlue", dark: true);
        ThemeEditor editor = new ThemeEditor();
        global::Avalonia.Controls.Window window = new global::Avalonia.Controls.Window { Width = 160, Height = 1600, Content = editor, Title = "RetroTest" };
        window.Show();
        try
        {
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            ComboBox pick = Named<ComboBox>(window, "ThemeEditorPick");
            pick.SelectedIndex = 0;
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.That(editor.EditingId, Is.EqualTo(id));
            Assert.That(Named<Grid>(window, "ThemeEditorColours").IsVisible, Is.True, "The colours show once a theme is picked");
            Save(window, "theme-editor-narrow");

            System.Text.StringBuilder cut = new System.Text.StringBuilder();
            int looked = 0;
            System.Collections.Generic.List<global::Avalonia.Visual> pending = new System.Collections.Generic.List<global::Avalonia.Visual> { editor };
            for (int i = 0; i < pending.Count; i++)
            {
                global::Avalonia.Visual v = pending[i];
                if (v is Control c && !c.IsEffectivelyVisible)
                    continue;
                if (v is TextBlock || v is Button || v is ComboBox || v is TextBox)
                {
                    looked++;
                    Point? right = v.TranslatePoint(new Point(v.Bounds.Width, 0), editor);
                    if (right == null || right.Value.X > editor.Bounds.Width + 0.5)
                        cut.Append("\n  " + v.GetType().Name + " " + ((v as Control)?.Name ?? (v as TextBlock)?.Text) + " ends at " + right?.X + " of " + editor.Bounds.Width);
                }

                pending.AddRange(global::Avalonia.VisualTree.VisualExtensions.GetVisualChildren(v));
            }

            Assert.That(looked, Is.GreaterThan(20), "parts looked at");
            Assert.That(cut.ToString(), Is.Empty, "Nothing ends past the card");
        }
        finally
        {
            window.Close();
            themes.DeleteUserTheme(id);
        }
    }

    private static string Texts(Panel panel)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < panel.Children.Count; i++)
        {
            if (panel.Children[i] is TextBlock t)
                sb.Append(t.Text).Append('|');
        }

        return sb.ToString();
    }

    private static T Named<T>(global::Avalonia.Visual under, string name)
        where T : Control
    {
        return Find<T>(under, name) ?? throw new AssertionException("No " + typeof(T).Name + " named " + name);
    }

    private static T? Find<T>(global::Avalonia.Visual under, string name)
        where T : Control
    {
        List<global::Avalonia.Visual> all = new List<global::Avalonia.Visual>(global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(under));
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is T c && c.Name == name)
                return c;
        }

        return null;
    }

    private static void Save(global::Avalonia.Controls.Window window, string name)
    {
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        global::Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        global::Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(window)!.Save(Path.Combine(folder, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static Color Window()
    {
        // Read through an open window, as the app's own windows see it.
        global::Avalonia.Controls.Window w = new global::Avalonia.Controls.Window();
        w.Show();
        try
        {
            Assert.That(w.TryFindResource(ThemeKeys.Window, w.ActualThemeVariant, out object? brush), Is.True);
            return ((ISolidColorBrush)brush!).Color;
        }
        finally
        {
            w.Close();
        }
    }
}

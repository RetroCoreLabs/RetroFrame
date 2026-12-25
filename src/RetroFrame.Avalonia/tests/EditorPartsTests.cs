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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The parts for editor apps with one open document (UI style guide section 18): the tool row with named groups, the
/// right panel, and the app colour roles with a set per kind of theme.
/// </summary>
[TestFixture]
public class EditorPartsTests
{
    private string _folder = string.Empty;
    private string _before = string.Empty;

    /// <summary>
    /// A fresh themes folder, and the theme choice remembered.
    /// </summary>
    [SetUp]
    public void MakeFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "RetroFrameEditor-" + Guid.NewGuid().ToString("N"));
        _before = ThemeManager.Instance.SavedChoice;
    }

    /// <summary>
    /// The theme choice put back and the folder deleted.
    /// </summary>
    [TearDown]
    public void RemoveFolder()
    {
        ThemeManager.Instance.RemoveAppColours("TestEditor");
        ThemeManager.Instance.RemoveAppColours("EditorTest");
        ThemeManager.Instance.LoadUserThemes(Path.Combine(_folder, "empty"));
        if (Application.Current != null)
            ThemeManager.Instance.Initialize(Application.Current, _before, null);
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// Groups show their names; in a one-on group only one tool is on and it stays on when clicked again; a narrow row
    /// moves whole groups from the right into the more menu, whose entry does what the button does. An icon button's
    /// entry is its tooltip; a button with words on it is listed by those words, not by its tooltip.
    /// </summary>
    [AvaloniaTest]
    public void ToolRow_GroupsOneOnAndOverflow()
    {
        ThemeManager.Instance.Initialize(Application.Current!, null, null);
        ToolRow row = new ToolRow();
        int undone = 0;
        Button undo = Icon("Undo");
        undo.Click += (_, _) => undone++;
        Button export = new Button { Content = "Export" };
        ToolTip.SetTip(export, "The drawing as a picture, or the card for another program: a file in the downloads folder");
        row.AddGroup("Edit", false, undo, Icon("Redo"), export);
        ToggleButton select = Toggle("Select");
        ToggleButton wire = Toggle("Wire");
        ToggleButton bus = Toggle("Bus");
        select.IsChecked = true;
        row.AddGroup("Tools", true, select, wire, bus);
        row.AddGroup("Zoom", false, Icon("Zoom in"), Icon("Zoom out"), Icon("Fit"));
        row.AddGroup("Simulation", false, Icon("Run"), Icon("Pause"), Icon("Step"));
        AppFrame frame = new AppFrame { AppName = "Editor", ToolRow = row, Work = new TextBlock { Text = "drawing" } };
        Window window = new Window { Width = 1000, Height = 500, Content = frame };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<ContentControl>(window, "ToolRowHost").IsVisible, Is.True, "The row shows under the title row");
            Assert.That(Find<TextBlock>(window, "ToolGroup_Tools", "Tools"), Is.Not.Null, "The group's name shows");
            Assert.That(row.IsGroupShown("Simulation"), Is.True);
            Assert.That(Find<Button>(window, "ToolRowMore").IsVisible, Is.False, "No more button while all fit");

            wire.IsChecked = true;
            Assert.That(select.IsChecked, Is.False, "Wire on switches Select off");
            wire.IsChecked = false;
            Assert.That(wire.IsChecked, Is.True, "The tool that is on stays on");

            window.Width = 300;
            Dispatcher.UIThread.RunJobs();
            Assert.That(row.IsGroupShown("Edit"), Is.True, "Groups stay from the left");
            Assert.That(row.IsGroupShown("Simulation"), Is.False, "The right-hand group moved");
            Assert.That(Find<Button>(window, "ToolRowMore").IsVisible, Is.True);
            Save(window, "tool-row-narrow");

            window.Width = 120;
            Dispatcher.UIThread.RunJobs();
            Assert.That(row.IsGroupShown("Edit"), Is.False, "Very narrow: even the first group moves");
            Find<Button>(window, "ToolRowMore").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            ContextMenu menu = row.LastMoreMenu!;
            Assert.That(menu.Items.Count, Is.EqualTo(4), "A submenu per moved group");
            MenuItem edit = (MenuItem)menu.Items[0]!;
            Assert.That(edit.Header, Is.EqualTo("Edit"));
            MenuItem undoEntry = (MenuItem)edit.Items[0]!;
            Assert.That(undoEntry.Header, Is.EqualTo("Undo"), "An icon button's entry is its tooltip");
            Assert.That(((MenuItem)edit.Items[2]!).Header, Is.EqualTo("Export"), "A button with words on it is listed by them");
            Assert.That(((MenuItem)((MenuItem)menu.Items[1]!).Items[1]!).Header, Is.EqualTo("Wire"), "An icon toggle's entry is its tooltip");
            undoEntry.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            Assert.That(undone, Is.EqualTo(1), "The entry does what the button does");
            menu.Close();

            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            Assert.That(row.IsGroupShown("Simulation"), Is.True, "Wide again: every group is back");
            Save(window, "tool-row");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The right panel is gone while it has no content, 280 open, 48 as a strip and gone when hidden; its arrows switch
    /// open and strip; the tool row is gone while empty.
    /// </summary>
    [AvaloniaTest]
    public void RightPanel_ThreeStates()
    {
        ThemeManager.Instance.Initialize(Application.Current!, null, null);
        AppFrame frame = new AppFrame { AppName = "Editor", Work = new TextBlock { Text = "drawing" } };
        Window window = new Window { Width = 1000, Height = 500, Content = frame };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Border right = Find<Border>(window, "RightPanelHost");
            Assert.That(right.IsVisible, Is.False, "No content, no panel");
            Assert.That(Find<ContentControl>(window, "ToolRowHost").IsVisible, Is.False, "No tool row, no row");

            frame.RightPanel = new TextBlock { Text = "Details" };
            Dispatcher.UIThread.RunJobs();
            Assert.That(right.IsVisible, Is.True);
            Assert.That(right.Bounds.Width, Is.EqualTo(AppFrame.RightOpenWidth));
            Assert.That(right.Bounds.X, Is.GreaterThan(600), "On the right");
            Save(window, "right-panel-open");

            Find<Button>(window, "RightPanelShrink").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.RightPanelState, Is.EqualTo(SidePanelState.Narrow));
            Assert.That(right.Bounds.Width, Is.EqualTo(AppFrame.NarrowWidth));
            Save(window, "right-panel-narrow");

            Find<Button>(window, "RightPanelWiden").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(frame.RightPanelState, Is.EqualTo(SidePanelState.Open));
            frame.CycleRightPanel();
            frame.CycleRightPanel();
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.RightPanelState, Is.EqualTo(SidePanelState.Hidden));
            Assert.That(right.IsVisible, Is.False);
            frame.RightPanelWidth = 50;
            Assert.That(frame.RightPanelWidth, Is.EqualTo(AppFrame.SmallestOpenWidth), "Never narrower than the smallest open width");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The theme in use picks the light, dark or high-contrast set; a user set replaces the fixed one for its kind,
    /// is saved as a file, read back at start, and removed again.
    /// </summary>
    [AvaloniaTest]
    public void AppColours_SetPerKindAndUserSet()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        themes.LoadUserThemes(_folder);
        Color lightPaper = Color.Parse("#FBFAF5");
        Color darkPaper = Color.Parse("#1D2128");
        Color hcPaper = Color.Parse("#000000");
        themes.RegisterAppColours(
            "TestEditor",
            new Dictionary<string, Color> { ["paper"] = lightPaper, ["ink"] = Colors.Black },
            new Dictionary<string, Color> { ["paper"] = darkPaper, ["ink"] = Colors.White },
            new Dictionary<string, Color> { ["paper"] = hcPaper, ["ink"] = Colors.Yellow });
        string key = ThemeManager.AppColourKey("paper");

        Assert.That(themes.Apply("Light", persist: false), Is.True);
        Assert.That(themes.ActiveKind, Is.EqualTo(AppColourKind.Light));
        Assert.That(Paper(key), Is.EqualTo(lightPaper));
        Assert.That(themes.Apply("Nord", persist: false), Is.True);
        Assert.That(themes.ActiveKind, Is.EqualTo(AppColourKind.Dark));
        Assert.That(Paper(key), Is.EqualTo(darkPaper));
        Assert.That(themes.Apply("HighContrast", persist: false), Is.True);
        Assert.That(themes.ActiveKind, Is.EqualTo(AppColourKind.HighContrast), "An Accessible theme uses the high-contrast set");
        Assert.That(Paper(key), Is.EqualTo(hcPaper));

        Color mine = Color.Parse("#102030");
        themes.Apply("Nord", persist: false);
        themes.SetUserAppColours("TestEditor", AppColourKind.Dark, new Dictionary<string, Color> { ["paper"] = mine });
        Assert.That(Paper(key), Is.EqualTo(mine), "The user's dark set shows at once");
        Assert.That(themes.CurrentAppColours("TestEditor")["ink"], Is.EqualTo(Colors.White), "A role left out keeps the fixed colour");
        string file = themes.AppColourFile("TestEditor", AppColourKind.Dark)!;
        Assert.That(File.Exists(file), Is.True, "Saved as a file in the themes folder");
        Assert.That(File.ReadAllText(file), Does.Contain("#102030"));

        themes.Apply("Light", persist: false);
        Assert.That(Paper(key), Is.EqualTo(lightPaper), "Only the dark kind changed");

        // Read back from the file, as at the next start.
        themes.LoadUserThemes(Path.Combine(_folder, "elsewhere"));
        Assert.That(themes.HasUserAppColours("TestEditor", AppColourKind.Dark), Is.False);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty, "The colours file is never read as a theme");
        Assert.That(themes.HasUserAppColours("TestEditor", AppColourKind.Dark), Is.True);
        Assert.That(themes.AppColours("TestEditor", AppColourKind.Dark)["paper"], Is.EqualTo(mine));

        themes.ClearUserAppColours("TestEditor", AppColourKind.Dark);
        Assert.That(File.Exists(file), Is.False);
        Assert.That(themes.AppColours("TestEditor", AppColourKind.Dark)["paper"], Is.EqualTo(darkPaper), "Back to the fixed set");

        Assert.Throws<ArgumentException>(() => themes.RegisterAppColours(
            "Broken",
            new Dictionary<string, Color> { ["paper"] = lightPaper },
            new Dictionary<string, Color> { ["ink"] = darkPaper },
            new Dictionary<string, Color> { ["paper"] = hcPaper }));
    }

    /// <summary>
    /// The editor in Settings, Appearance shows the app's colours for the kind in use, a change makes the user's own set
    /// for that kind, and "Use the standard colours" goes back.
    /// </summary>
    [AvaloniaTest]
    public void AppColoursEditor_MakesAndClearsTheUserSet()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        themes.LoadUserThemes(_folder);
        themes.RegisterAppColours(
            "EditorTest",
            new Dictionary<string, Color> { ["paper"] = Colors.White, ["ink"] = Colors.Black },
            new Dictionary<string, Color> { ["paper"] = Colors.Black, ["ink"] = Colors.White },
            new Dictionary<string, Color> { ["paper"] = Colors.Black, ["ink"] = Colors.Yellow });
        themes.Apply("Nord", persist: false);
        SettingsTab settings = new SettingsTab();
        Window window = new Window { Width = 900, Height = 900, Content = settings };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            AppColoursEditor editor = Find<AppColoursEditor>(window, "AppColoursEditor");
            Assert.That(editor.IsVisible, Is.True, "Shown once an app registered colours");
            Assert.That(Find<ComboBox>(window, "AppColoursKind").SelectedIndex, Is.EqualTo(1), "Starts on the kind in use (dark)");
            TextBox paper = Find<TextBox>(window, "AppColour_paper");
            Assert.That(paper.Text, Is.EqualTo("#000000"));
            Assert.That(Find<Button>(window, "AppColoursReset").IsEnabled, Is.False, "Nothing to reset yet");

            paper.Text = "#203040";
            paper.RaiseEvent(new global::Avalonia.Input.KeyEventArgs { RoutedEvent = global::Avalonia.Input.InputElement.KeyDownEvent, Key = global::Avalonia.Input.Key.Enter });
            Assert.That(themes.HasUserAppColours("EditorTest", AppColourKind.Dark), Is.True, "A change makes the user's set");
            Assert.That(Paper(ThemeManager.AppColourKey("paper")), Is.EqualTo(Color.Parse("#203040")), "Shown at once");

            paper.Text = "not a colour";
            paper.RaiseEvent(new global::Avalonia.Input.KeyEventArgs { RoutedEvent = global::Avalonia.Input.InputElement.KeyDownEvent, Key = global::Avalonia.Input.Key.Enter });
            Assert.That(paper.Classes.Contains("error"), Is.True, "A wrong colour is marked, not saved");

            Find<Button>(window, "AppColoursReset").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(themes.HasUserAppColours("EditorTest", AppColourKind.Dark), Is.False);
            Assert.That(paper.Text, Is.EqualTo("#000000"), "Back to the standard colours");
            editor.BringIntoView();
            Save(window, "app-colours-editor");
        }
        finally
        {
            window.Close();
        }
    }

    private static Color Paper(string key)
    {
        Assert.That(Application.Current!.Resources.TryGetResource(key, null, out object? value), Is.True, key + " is a resource");
        return ((ISolidColorBrush)value!).Color;
    }

    private static Button Icon(string tip)
    {
        Button b = new Button { Content = tip.Substring(0, 1), Width = 24, Height = 24 };
        b.Classes.Add("icon");
        ToolTip.SetTip(b, tip);
        return b;
    }

    private static ToggleButton Toggle(string tip)
    {
        ToggleButton b = new ToggleButton { Content = tip.Substring(0, 1), Width = 24, Height = 24 };
        b.Classes.Add("icon");
        ToolTip.SetTip(b, tip);
        return b;
    }

    private static T Find<T>(Window window, string name)
        where T : Control
    {
        using IEnumerator<Visual> e = window.GetVisualDescendants().GetEnumerator();
        while (e.MoveNext())
        {
            if (e.Current is T control && control.Name == name)
                return control;
        }

        Assert.Fail(name + " is not in the window");
        return null!;
    }

    // A text inside a named control.
    private static TextBlock Find<T>(Window window, string owner, string text)
        where T : TextBlock
    {
        Control box = Find<Control>(window, owner);
        using IEnumerator<Visual> e = box.GetVisualDescendants().GetEnumerator();
        while (e.MoveNext())
        {
            if (e.Current is TextBlock t && t.Text == text)
                return t;
        }

        Assert.Fail("no " + text + " in " + owner);
        return null!;
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        WriteableBitmap? frame = window.CaptureRenderedFrame();
        Assert.That(frame, Is.Not.Null);
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "editor-parts");
        Directory.CreateDirectory(folder);
        frame!.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }
}

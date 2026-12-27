//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.IO;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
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
/// The main-window frame every Retro app uses (UI style guide section 2): side panel states, Ctrl+B, the error strip
/// and the bottom row.
/// </summary>
[TestFixture]
public class AppFrameTests
{
    /// <summary>
    /// The side panel is 240 open, 48 as a strip, gone when hidden; the button and Ctrl+B cycle it; open shows full
    /// names and the strip shows badges. Pictures of the three states are saved in app-frame.
    /// </summary>
    /// <summary>
    /// "+ New theme" in the frame's theme picker runs the Settings command with "Appearance" when the app has no handler
    /// of its own, and the app's handler instead when it has one.
    /// </summary>
    [AvaloniaTest]
    public void NewThemeTile_OpensSettingsAtAppearance()
    {
        object? asked = null;
        AppFrame frame = new AppFrame { SettingsCommand = new Run(p => asked = p) };
        Window window = new Window { Width = 900, Height = 700, Content = frame };
        window.Show();
        try
        {
            Button tile = Tile(frame.ThemePicker.Choices);
            tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.That(asked, Is.EqualTo(SettingsTab.AppearanceTitle));
            int own = 0;
            asked = null;
            frame.EditThemesRequested += () => own++;
            tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.That(own, Is.EqualTo(1), "The app's own handler");
            Assert.That(asked, Is.Null, "instead of the Settings command");
        }
        finally
        {
            window.Close();
        }
    }

    private static Button Tile(Control under)
    {
        List<global::Avalonia.LogicalTree.ILogical> all = new List<global::Avalonia.LogicalTree.ILogical>(global::Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(under));
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is Button b && b.Name == "NewThemeTile")
                return b;
        }

        throw new AssertionException("No NewThemeTile");
    }

    // A command that runs a delegate.
    private sealed class Run : ICommand
    {
        private readonly System.Action<object?> _what;

        public Run(System.Action<object?> what)
        {
            _what = what;
        }

        public event System.EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter)
        {
            return true;
        }

        public void Execute(object? parameter)
        {
            _what(parameter);
        }
    }

    [AvaloniaTest]
    public void SidePanel_ThreeStates()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        (Window window, AppFrame frame) = Open();
        try
        {
            Border side = Find<Border>(window, "SidePanelHost");
            SideNavItem first = Find<SideNavItem>(window, "NavDashboard");
            Assert.That(side.Bounds.Width, Is.EqualTo(AppFrame.OpenWidth));
            Assert.That(Text(first, "nav-full").IsEffectivelyVisible, Is.True, "Open shows the full name");
            Assert.That(Text(first, "nav-badge").IsEffectivelyVisible, Is.False);
            Save(window, "open");

            Click(Find<Button>(window, "SidePanelButton"));
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow));
            Assert.That(side.Bounds.Width, Is.EqualTo(AppFrame.NarrowWidth));
            Assert.That(Text(first, "nav-badge").IsEffectivelyVisible, Is.True, "The strip shows the badge");
            Assert.That(Text(first, "nav-badge").Text, Is.EqualTo("DB"));
            Assert.That(Text(first, "nav-full").IsEffectivelyVisible, Is.False);
            Save(window, "narrow");

            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Hidden), "Ctrl+B moves to the next state");
            Assert.That(side.IsVisible, Is.False);
            Save(window, "hidden");

            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// Dragging the open panel's edge changes its width, below 120 it snaps to the strip and dragging back opens it;
    /// a double-click goes back to 240.
    /// </summary>
    [AvaloniaTest]
    public void SidePanel_EdgeIsDragged()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Border side = Find<Border>(window, "SidePanelHost");
            Drag(window, 238, 320);
            Assert.That(side.Bounds.Width, Is.EqualTo(320));
            Assert.That(frame.SidePanelWidth, Is.EqualTo(320));

            window.MouseDown(new Point(318, 200), MouseButton.Left);
            window.MouseMove(new Point(60, 200));
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow), "below 120 it is the strip");
            Assert.That(Find<Border>(window, "SidePanelEdge").IsVisible, Is.True, "the edge stays while it is dragged");
            window.MouseMove(new Point(200, 200));
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open), "the same drag can be taken back");
            Assert.That(side.Bounds.Width, Is.EqualTo(200));
            window.MouseUp(new Point(200, 200), MouseButton.Left);
            window.MouseMove(new Point(196, 200));
            Dispatcher.UIThread.RunJobs();
            Assert.That(side.Bounds.Width, Is.EqualTo(200), "nothing moves after the button is let go");

            window.MouseDown(new Point(198, 200), MouseButton.Left);
            window.MouseUp(new Point(198, 200), MouseButton.Left);
            window.MouseDown(new Point(198, 200), MouseButton.Left);
            window.MouseUp(new Point(198, 200), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.That(side.Bounds.Width, Is.EqualTo(AppFrame.OpenWidth), "a double-click restores the width");

            frame.SidePanelWidth = 10;
            Assert.That(frame.SidePanelWidth, Is.EqualTo(AppFrame.SmallestOpenWidth), "a bad saved width is put right");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// A frame made narrower than 600 moves an open panel to the strip and back when it is widened, unless the user
    /// chose a state since; the choice an app keeps stays open meanwhile.
    /// </summary>
    [AvaloniaTest]
    public void SidePanel_NarrowFrameMakesItAStrip()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Resize(window, 590);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow));
            Assert.That(frame.ChosenSidePanelState, Is.EqualTo(SidePanelState.Open), "what an app saves");
            Resize(window, 900);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open));

            Resize(window, 590);
            frame.SidePanelState = SidePanelState.Open;
            Resize(window, 580);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open), "opened by hand it stays open");

            frame.SidePanelState = SidePanelState.Narrow;
            Resize(window, 900);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow), "a strip chosen by hand stays a strip");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The summary shows only while the panel is hidden, and a click on it opens the panel.
    /// </summary>
    [AvaloniaTest]
    public void SidePanel_SummaryStandsInWhenHidden()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Button summary = Find<Button>(window, "SidePanelSummary");
            frame.SidePanelSummary = "1 of 4 connected";
            Assert.That(summary.IsVisible, Is.False);
            frame.SidePanelState = SidePanelState.Hidden;
            Dispatcher.UIThread.RunJobs();
            Assert.That(summary.IsEffectivelyVisible, Is.True);
            Assert.That(summary.Content, Is.EqualTo("1 of 4 connected"));
            Click(summary);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open));
            Assert.That(summary.IsVisible, Is.False);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The error strip shows while there is an error, and Dismiss runs the app's command and raises the event.
    /// </summary>
    [AvaloniaTest]
    public void ErrorStrip_ShowsAndDismisses()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Border strip = Find<Border>(window, "ErrorStrip");
            Assert.That(strip.IsVisible, Is.False);
            int commands = 0;
            int events = 0;
            frame.DismissErrorCommand = new Counter(() => { commands++; frame.ErrorMessage = null; });
            frame.ErrorDismissed += (_, _) => events++;

            frame.ErrorMessage = "The server refused the change: disk full.";
            Dispatcher.UIThread.RunJobs();
            Assert.That(strip.IsVisible, Is.True);
            Save(window, "error");

            Click(Find<Button>(window, "DismissError"));
            Assert.That(commands, Is.EqualTo(1));
            Assert.That(events, Is.EqualTo(1));
            Assert.That(strip.IsVisible, Is.False);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The bottom row: Settings only when the app gives a command, then the theme picker, then the status text.
    /// </summary>
    [AvaloniaTest]
    public void BottomRow_SettingsThenThemePicker()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Button settings = Find<Button>(window, "SettingsButton");
            Assert.That(settings.IsVisible, Is.False, "No settings command, no gear");
            int opened = 0;
            frame.SettingsCommand = new Counter(() => opened++);
            Dispatcher.UIThread.RunJobs();
            Assert.That(settings.IsVisible, Is.True);
            // A raised click event does not run a button's command (only a real press does), so run the command the
            // gear is bound to: that checks the gear carries the app's command.
            Assert.That(settings.Command, Is.SameAs(frame.SettingsCommand));
            settings.Command!.Execute(null);
            Assert.That(opened, Is.EqualTo(1));

            ThemePickerButton picker = Find<ThemePickerButton>(window, "ThemePicker");
            Point gear = settings.TranslatePoint(new Point(0, 0), window)!.Value;
            Point palette = picker.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.That(gear.X, Is.LessThan(palette.X), "Settings is first, the theme picker second");
            Assert.That(Find<TextBlock>(window, "StatusText").Text, Is.EqualTo("Connected to localhost:5001"));
            Assert.That(Find<TextBlock>(window, "StatusText"), Is.InstanceOf<SelectableTextBlock>(), "The status text can be selected and copied");
            Assert.That(Find<TextBlock>(window, "StatusText").FontSize, Is.EqualTo(11), "Sized by the bottom row's style, as every text there");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The frame marks the entry whose key is the page showing, and only that one.
    /// </summary>
    [AvaloniaTest]
    public void SelectedNavKey_MarksOneEntry()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            SideNavItem tnfs = Find<SideNavItem>(window, "NavTnfs");
            SideNavItem econet = Find<SideNavItem>(window, "NavEconet");
            frame.SelectedNavKey = "TNFS";
            Assert.That(tnfs.IsSelected, Is.True);
            Assert.That(econet.IsSelected, Is.False);
            Assert.That(tnfs.Classes.Contains("chosen"), Is.True);

            frame.SelectedNavKey = "Econet";
            Assert.That(tnfs.IsSelected, Is.False);
            Assert.That(econet.IsSelected, Is.True);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The app's menu sits in the title row right after the app's name; the key-command row is hidden until the app
    /// gives one and then sits directly above the bottom row, full width; the work margin is 24 unless the app sets it.
    /// </summary>
    [AvaloniaTest]
    public void TitleMenu_KeyRow_AndWorkMargin()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            ContentControl keyHost = Find<ContentControl>(window, "KeyRow");
            Assert.That(keyHost.IsVisible, Is.False, "No key row given, no row");
            Assert.That(Find<ContentControl>(window, "WorkArea").Margin, Is.EqualTo(new Thickness(24)));

            Menu menu = new Menu { Name = "AppMenu" };
            menu.Items.Add(new MenuItem { Header = "_File" });
            frame.TitleMenu = menu;
            // A dangerous key: only its cap is in the fault colour, the button itself has no fill.
            Border cap = new Border { Name = "DangerCap", Child = new TextBlock { Text = "F8" } };
            cap.Classes.Add("key-cap");
            StackPanel keyContent = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal };
            keyContent.Children.Add(cap);
            keyContent.Children.Add(new TextBlock { Text = "Delete" });
            Button dangerKey = new Button { Name = "DangerKey", Content = keyContent };
            dangerKey.Classes.Add("key-command");
            dangerKey.Classes.Add("danger");
            Border keys = new Border { Name = "Keys", Child = dangerKey };
            keys.Classes.Add("key-row");
            frame.KeyRow = keys;
            frame.WorkMargin = new Thickness(12);
            Dispatcher.UIThread.RunJobs();

            Point name = Find<TextBlock>(window, "AppName").TranslatePoint(new Point(0, 0), window)!.Value;
            Point menuAt = Find<Menu>(window, "AppMenu").TranslatePoint(new Point(0, 0), window)!.Value;
            Border titleRow = Find<Border>(window, "TitleRow");
            Assert.That(menuAt.X, Is.GreaterThan(name.X), "The menu follows the app's name");
            Assert.That(menuAt.Y, Is.LessThan(titleRow.Bounds.Height), "The menu is in the title row");

            Assert.That(keyHost.IsVisible, Is.True);
            Border bottom = Find<Border>(window, "BottomRow");
            Point keysAt = keys.TranslatePoint(new Point(0, 0), window)!.Value;
            Point bottomAt = bottom.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.That(keysAt.Y + keys.Bounds.Height, Is.EqualTo(bottomAt.Y).Within(0.5), "The key row sits directly above the bottom row");
            Assert.That(keys.Bounds.Height, Is.EqualTo(36), "Key-command row is 36 high");
            Assert.That(keys.Bounds.Width, Is.EqualTo(window.Bounds.Width).Within(0.5), "Full width");
            Assert.That(Find<ContentControl>(window, "WorkArea").Margin, Is.EqualTo(new Thickness(12)));
            global::Avalonia.Controls.Presenters.ContentPresenter keyFill = FindIn<global::Avalonia.Controls.Presenters.ContentPresenter>(Find<Button>(window, "DangerKey"), "PART_ContentPresenter");
            Assert.That(keyFill.Background, Is.EqualTo(global::Avalonia.Media.Brushes.Transparent), "A dangerous key has no red fill");
            Assert.That(window.TryFindResource(ThemeKeys.Fault, window.ActualThemeVariant, out object? fault), Is.True);
            Assert.That(((global::Avalonia.Media.ISolidColorBrush)Find<Border>(window, "DangerCap").BorderBrush!).Color, Is.EqualTo(((global::Avalonia.Media.ISolidColorBrush)fault!).Color), "Its cap is in the fault colour");
            Save(window, "menu-and-key-row");

            frame.KeyRow = null;
            Dispatcher.UIThread.RunJobs();
            Assert.That(keyHost.IsVisible, Is.False);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The arrows at the panel's top make it a strip and open it again; each is there only in its own state.
    /// </summary>
    [AvaloniaTest]
    public void PanelArrows_ShrinkAndWiden()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            Button shrink = Find<Button>(window, "SidePanelShrink");
            Button widen = Find<Button>(window, "SidePanelWiden");
            Assert.That(shrink.IsEffectivelyVisible, Is.True);
            Assert.That(widen.IsEffectivelyVisible, Is.False);
            Click(shrink);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow));
            Assert.That(shrink.IsEffectivelyVisible, Is.False);
            Assert.That(widen.IsEffectivelyVisible, Is.True);
            Click(widen);
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// An app can switch Ctrl+B off and on again; the button still works.
    /// </summary>
    [AvaloniaTest]
    public void CycleKey_CanBeSwitchedOff()
    {
        (Window window, AppFrame frame) = Open();
        try
        {
            frame.CycleKeyEnabled = false;
            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Open), "Ctrl+B is left to the app");
            frame.CycleKeyEnabled = true;
            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.That(frame.SidePanelState, Is.EqualTo(SidePanelState.Narrow));
        }
        finally
        {
            window.Close();
        }
    }

    private static (Window Window, AppFrame Frame) Open()
    {
        StackPanel nav = new StackPanel();
        TextBlock group = new TextBlock { Text = "SERVERS" };
        group.Classes.Add("nav-group");
        nav.Children.Add(group);
        nav.Children.Add(new SideNavItem { Name = "NavDashboard", Text = "Dashboard", Badge = "DB", IsSelected = true });
        nav.Children.Add(new SideNavItem { Name = "NavTnfs", Key = "TNFS", Text = "TNFS Monitor", Badge = "TN" });
        nav.Children.Add(new SideNavItem { Name = "NavEconet", Key = "Econet", Text = "Econet Monitor" });
        StackPanel work = new StackPanel { Spacing = 12 };
        TextBlock heading = new TextBlock { Text = "Dashboard" };
        heading.Classes.Add("heading");
        work.Children.Add(heading);
        Border card = new Border { Child = new TextBlock { Text = "A card in the work area." } };
        card.Classes.Add("card");
        work.Children.Add(card);
        AppFrame frame = new AppFrame
        {
            AppName = "RetroTest",
            SidePanel = nav,
            Work = work,
            StatusText = "Connected to localhost:5001",
            TitleRight = new Button { Content = "Stop Server" },
            BottomRight = new TextBlock { Text = "MCP 127.0.0.1:5720   v0.1.0" },
        };
        Window window = new Window { Width = 900, Height = 500, Content = frame };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, frame);
    }

    private static void Drag(Window window, double from, double to)
    {
        window.MouseDown(new Point(from, 200), MouseButton.Left);
        window.MouseMove(new Point(to, 200));
        window.MouseUp(new Point(to, 200), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Resize(Window window, double width)
    {
        window.Width = width;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static TextBlock Text(Control owner, string cls)
    {
        using IEnumerator<Visual> e = owner.GetVisualDescendants().GetEnumerator();
        while (e.MoveNext())
        {
            if (e.Current is TextBlock t && t.Classes.Contains(cls))
                return t;
        }

        Assert.Fail("no " + cls);
        return null!;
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

        Assert.Fail(name + " is not in the frame");
        return null!;
    }

    private static T FindIn<T>(Visual owner, string name)
        where T : Control
    {
        using IEnumerator<Visual> e = owner.GetVisualDescendants().GetEnumerator();
        while (e.MoveNext())
        {
            if (e.Current is T control && control.Name == name)
                return control;
        }

        Assert.Fail(name + " is not inside " + owner);
        return null!;
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        WriteableBitmap? frame = window.CaptureRenderedFrame();
        Assert.That(frame, Is.Not.Null);
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        frame!.Save(Path.Combine(folder, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    // A command that runs a test's counter.
    private sealed class Counter : ICommand
    {
        private readonly System.Action _run;

        public Counter(System.Action run)
        {
            _run = run;
        }

        public event System.EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _run();
    }
}

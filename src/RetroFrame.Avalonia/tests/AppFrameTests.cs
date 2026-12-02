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

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        WriteableBitmap? frame = window.CaptureRenderedFrame();
        Assert.That(frame, Is.Not.Null);
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        frame!.Save(Path.Combine(folder, name + ".png"));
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

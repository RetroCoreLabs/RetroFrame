//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using NUnit.Framework;
using RetroFrame.Avalonia.Commands;
using RetroFrame.Avalonia.Controls;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// Tool windows: one copy of each, in a window of its own or as a tab, and the same content in both places.
/// </summary>
[TestFixture]
public class ToolWindowsTests
{
    private static Window Open(out PageTabs tabs, out ToolWindows tools)
    {
        tabs = new PageTabs();
        Window main = new Window { Width = 800, Height = 500, Content = tabs };
        tabs.Open("overview", "Overview", new TextBlock(), pinned: true);
        main.Show();
        tools = new ToolWindows(tabs, main);
        tools.Register("log", "Log", LineIcons.Lines, _ => Tool("log text"));
        tools.Register("pad", "PAD", LineIcons.Prompt, n => Tool("pad " + n), several: true);
        return main;
    }

    private static Window Tool(string text)
    {
        TextBlock block = new TextBlock();
        block.Bind(TextBlock.TextProperty, new global::Avalonia.Data.Binding());
        return new Window { Width = 300, Height = 200, Content = block, DataContext = text };
    }

    private static TextBlock TextOf(Control content) => (TextBlock)((DockPanel)content).Children[1];

    /// <summary>
    /// Opening a tool again brings the open one back; a tool that may be open several times gets a number.
    /// </summary>
    [AvaloniaTest]
    public void Open_KeepsOneCopy_AndNumbersTheOthers()
    {
        Window main = Open(out _, out ToolWindows tools);
        Window log = tools.Open("log");
        Assert.That(tools.Open("log"), Is.SameAs(log));
        Assert.That(log.IsVisible, Is.True);
        Assert.That(log.Owner, Is.SameAs(main), "in front of the main window, and closed with it");
        Assert.Throws<ArgumentException>(() => tools.OpenAnother("log"));

        Window pad = tools.Open("pad");
        Window second = tools.OpenAnother("pad");
        Assert.That(second, Is.Not.SameAs(pad));
        Assert.That(tools.OpenKeys, Is.EqualTo(new[] { "log", "pad", "pad-2" }));
        Assert.That(tools.Open("pad"), Is.SameAs(pad), "the key of the first copy is its name");

        pad.Close();
        Assert.That(tools.Open("pad"), Is.SameAs(second), "the copy that is left");
        Assert.That(tools.OpenAnother("pad"), Is.Not.SameAs(second));
        Assert.That(tools.OpenKeys, Is.EqualTo(new[] { "log", "pad-2", "pad" }), "the free number is used again");
        Assert.Throws<ArgumentException>(() => tools.Open("nothing"));
        main.Close();
        Assert.That(tools.OpenKeys, Is.Empty);
    }

    /// <summary>
    /// The pop-out button moves the whole content into a tab and back; what it shows stays, and the place is remembered.
    /// </summary>
    [AvaloniaTest]
    public void PutBackAndPopOut_MoveTheSameContent()
    {
        Window main = Open(out PageTabs tabs, out ToolWindows tools);
        int moved = 0;
        tools.Moved += (_, _) => moved++;
        Window log = tools.Open("log");
        DockPanel frame = (DockPanel)log.Content!;
        PopOutButton button = (PopOutButton)((DockPanel)((Border)frame.Children[0]).Child!).Children[0];
        Assert.That(button.IsInOwnWindow, Is.True);

        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.That(tools.IsTab("log"), Is.True);
        Assert.That(log.IsVisible, Is.False);
        Assert.That(tabs.SelectedKey, Is.EqualTo("log"));
        Assert.That(button.IsInOwnWindow, Is.False);
        Assert.That(TextOf(frame).Text, Is.EqualTo("log text"), "shown outside its window too");
        Assert.That(TopLevel.GetTopLevel(frame), Is.SameAs(main));
        Assert.That(tools.AsTabs, Is.EqualTo("log"));

        tabs.RequestPopOut("log");
        Dispatcher.UIThread.RunJobs();
        Assert.That(tools.IsTab("log"), Is.False);
        Assert.That(tools.IsOpen("log"), Is.True, "moving is not closing");
        Assert.That(log.IsVisible, Is.True);
        Assert.That(TopLevel.GetTopLevel(frame), Is.SameAs(log));
        Assert.That(TextOf(frame).Text, Is.EqualTo("log text"));
        Assert.That(tabs.Count, Is.EqualTo(1));
        Assert.That(tools.AsTabs, Is.Empty);
        Assert.That(moved, Is.EqualTo(2));
        main.Close();
    }

    /// <summary>
    /// A tool that was last a tab opens as a tab; closing the tab closes its window, and closing the window its tab.
    /// </summary>
    [AvaloniaTest]
    public void AToolThatIsATab_ClosesWithItsWindow_BothWays()
    {
        Window main = Open(out PageTabs tabs, out ToolWindows tools);
        tools.AsTabs = "log";
        int closed = 0;
        int toolClosed = 0;
        tools.Opening += (_, window) => window.Closed += (_, _) => closed++;
        tools.Closed += (_, _) => toolClosed++;

        tools.Open("log");
        Assert.That(tools.IsTab("log"), Is.True);
        tabs.CloseByUser("log");
        Assert.That(closed, Is.EqualTo(1), "the window's own clean-up runs");
        Assert.That(tools.IsOpen("log"), Is.False);

        Window again = tools.Open("log");
        again.Close();
        Assert.That(closed, Is.EqualTo(2));
        Assert.That(tabs.Count, Is.EqualTo(1), "its tab is gone");
        Assert.That(toolClosed, Is.EqualTo(2));
        main.Close();
    }

    /// <summary>
    /// The commands every app has: say what is open, move a tool, read its text, answer the question on the screen.
    /// </summary>
    [AvaloniaTest]
    public void FrameCommands_DoAndSayWhatIsOnTheScreen()
    {
        Window main = Open(out PageTabs tabs, out ToolWindows tools);
        AppFrame frame = new AppFrame { AppName = "TestApp" };
        main.Content = null;
        frame.Work = tabs;
        main.Content = frame;
        UiCommands commands = new UiCommands();
        FrameCommands.Add(commands, frame, tabs, tools);

        commands.Run("ui.tool.open", "log");
        commands.Run("ui.tool.dock", "log");
        Dispatcher.UIThread.RunJobs();
        string state = commands.Run("ui.state");
        Assert.That(state, Does.Contain("\"app\":\"TestApp\"").And.Contain("\"tabShown\":\"log\"").And.Contain("\"place\":\"tab\"").And.Contain("\"dialog\":null"));
        Assert.That(commands.Run("ui.tool.read", "log"), Is.EqualTo("log text" + Environment.NewLine));
        Assert.That(commands.Run("ui.window.read"), Does.Contain("log text"));

        commands.Run("ui.tool.undock", "log");
        Assert.That(tools.IsTab("log"), Is.False);
        commands.Run("ui.tool.close", "log");
        Assert.That(tools.IsOpen("log"), Is.False);
        Assert.Throws<ArgumentException>(() => commands.Run("ui.tool.close", "log"));
        Assert.Throws<ArgumentException>(() => commands.Run("ui.tab.close"), "the first tab stays");
        Assert.Throws<ArgumentException>(() => commands.Run("ui.dialog.press", "Yes"));

        System.Threading.Tasks.Task<string?> asked = Dialogs.AskAsync(main, new DialogRequest { AppName = "TestApp", Heading = "Stop it?", Buttons = new[] { "Stop" } });
        Dispatcher.UIThread.RunJobs();
        Assert.That(commands.Run("ui.state"), Does.Contain("Stop it?"));
        Assert.Throws<ArgumentException>(() => commands.Run("ui.dialog.press", "Go"));
        commands.Run("ui.dialog.press", "Stop");
        Dispatcher.UIThread.RunJobs();
        Assert.That(asked.IsCompleted && asked.Result == "Stop", Is.True);
        main.Close();
    }

    /// <summary>
    /// A terminal as a tab gets every key, also the main window's shortcuts; Right Ctrl alone gives them back. In its own
    /// window nothing is switched off.
    /// </summary>
    [AvaloniaTest]
    public void ATerminalAsATab_GetsEveryKey_UntilRightCtrl()
    {
        Window main = Open(out PageTabs tabs, out ToolWindows tools);
        int shortcut = 0;
        UiCommands commands = new UiCommands();
        commands.Add(new UiCommand("ui.b", "b", null, null, _ => (++shortcut).ToString()));
        main.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.B, KeyModifiers.Control), Command = commands.RunCommand, CommandParameter = "ui.b" });
        int bindings = main.KeyBindings.Count;
        List<Key> got = new List<Key>();
        tools.Register("term", "Terminal", LineIcons.Prompt, _ =>
        {
            Border screen = new Border { Focusable = true, Child = new TextBlock { Text = "screen" } };
            screen.KeyDown += (_, e) => got.Add(e.Key);
            return new Window { Content = screen };
        }, takesAllKeys: true);

        string KeyAfterOpening()
        {
            tools.Open("term");
            return "term";
        }

        tools.Open("term");
        Dispatcher.UIThread.RunJobs();
        Assert.That(main.KeyBindings.Count, Is.EqualTo(bindings), "its own window leaves the main window alone");
        tools.PutBack("term");
        Dispatcher.UIThread.RunJobs();

        // The same when it is docked with its window only just opened.
        tools.Close("term");
        tools.PopOut(KeyAfterOpening());
        tools.PutBack("term");
        Dispatcher.UIThread.RunJobs();

        main.KeyPress(Key.B, RawInputModifiers.Control, PhysicalKey.B, null);
        main.KeyPress(Key.W, RawInputModifiers.Control, PhysicalKey.W, null);
        Assert.That(got, Is.EqualTo(new[] { Key.B, Key.W }));
        Assert.That(shortcut, Is.EqualTo(0));
        Assert.That(tools.IsOpen("term"), Is.True, "Ctrl+W did not close the tab");

        main.KeyPress(Key.RightCtrl, RawInputModifiers.Control, PhysicalKey.ControlRight, null);
        main.KeyRelease(Key.RightCtrl, RawInputModifiers.None, PhysicalKey.ControlRight, null);
        Dispatcher.UIThread.RunJobs();
        main.KeyPress(Key.B, RawInputModifiers.Control, PhysicalKey.B, null);
        Assert.That(shortcut, Is.EqualTo(1), "the shortcuts are back");
        Assert.That(main.KeyBindings.Count, Is.EqualTo(bindings));

        // Leaving for another tab gives them back too, and coming back takes them again.
        tabs.Show("term");
        Dispatcher.UIThread.RunJobs();
        Assert.That(main.KeyBindings.Count, Is.EqualTo(0));
        tabs.Show("overview");
        Dispatcher.UIThread.RunJobs();
        Assert.That(main.KeyBindings.Count, Is.EqualTo(bindings));
        main.Close();
    }

    /// <summary>
    /// A command from a menu takes its argument after a space; a refused one is told to the window, not thrown at it.
    /// </summary>
    [AvaloniaTest]
    public void Commands_RunByNameFromAMenu_AndSayWhyNot()
    {
        UiCommands commands = new UiCommands();
        string? got = null;
        commands.Add(new UiCommand("ui.tool.open", "Opens a tool.", "tool", "its name", a =>
        {
            if (a == "bad")
                throw new ArgumentException("no such tool");
            got = a;
            return "opened";
        }));
        string? refused = null;
        commands.Refused += message => refused = message;

        commands.RunCommand.Execute("ui.tool.open packets");
        Assert.That(got, Is.EqualTo("packets"));
        commands.RunCommand.Execute("ui.tool.open bad");
        Assert.That(refused, Is.EqualTo("no such tool"));
        commands.RunCommand.Execute("ui.tool.open");
        Assert.That(refused, Does.Contain("needs tool"));
        Assert.That(commands.Run("ui_tool_open", "x"), Is.EqualTo("opened"), "by its MCP name too");
        Assert.Throws<ArgumentException>(() => commands.Run("ui.nothing"));
        Assert.Throws<InvalidOperationException>(() => commands.Add(commands.All[0]));
    }
}

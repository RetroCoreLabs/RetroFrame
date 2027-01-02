//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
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
        PopOutButton button = (PopOutButton)((Border)frame.Children[0]).Child!;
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

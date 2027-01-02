//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Commands;

/// <summary>
/// The named commands every app with the shared frame has: its side panel, tabs, tools, theme and questions, and one that
/// says what is on the screen. An app adds its own beside them.
/// </summary>
public static class FrameCommands
{
    /// <summary>
    /// Adds them all.
    /// </summary>
    /// <param name="commands">
    /// The app's commands.
    /// </param>
    /// <param name="frame">
    /// The main window's frame.
    /// </param>
    /// <param name="tabs">
    /// Its page tabs.
    /// </param>
    /// <param name="tools">
    /// Its tool windows.
    /// </param>
    public static void Add(UiCommands commands, AppFrame frame, PageTabs tabs, ToolWindows tools)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(tools);

        commands.Add(new UiCommand("ui.state", "Says what is on the screen: the open tabs and the one shown, the tools that can be opened and the open ones, a question waiting for an answer, the error strip, the side panel and the theme. Call it first.", null, null,
            _ => State(frame, tabs, tools)));
        commands.Add(new UiCommand("ui.window.read", "Reads the text on the main window, the tab shown included.", null, null, _ => TextOn(frame)));

        commands.Add(new UiCommand("ui.tool.open", "Opens a tool where it last was (its own window, or a tab), or brings it to the front when it is open.", "tool", "a name from tools in ui.state",
            a => { tools.Open(a!); return Opened(tools, a!); }));
        commands.Add(new UiCommand("ui.tool.another", "Opens one more copy of a tool that may be open several times.", "tool", "a name from tools in ui.state",
            a => { tools.OpenAnother(a!); return "Open: " + string.Join(", ", tools.OpenKeys) + "."; }));
        commands.Add(new UiCommand("ui.tool.dock", "Moves an open tool into the main window as a tab, as its button \"Back to main window\" does. It opens there from now on.", "tool", "a key from openTools in ui.state",
            a => { tools.PutBack(a!); return a + " is a tab."; }));
        commands.Add(new UiCommand("ui.tool.undock", "Moves a tool out of the main window into its own, as its button \"Open in own window\" does. It opens there from now on.", "tool", "a key from openTools in ui.state",
            a => { tools.PopOut(a!); return a + " is in its own window."; }));
        commands.Add(new UiCommand("ui.tool.close", "Closes an open tool.", "tool", "a key from openTools in ui.state",
            a => tools.Close(a!) ? a + " is closed." : throw new ArgumentException(a + " is not open.")));
        commands.Add(new UiCommand("ui.tool.read", "Reads the text an open tool shows now.", "tool", "a key from openTools in ui.state",
            a => TextOn(tools.ContentOf(a!) ?? throw new ArgumentException(a + " is not open."))));

        commands.Add(new UiCommand("ui.tab.show", "Shows an open tab.", "tab", "a key from tabs in ui.state", a =>
        {
            tabs.Show(a!);
            return tabs.SelectedKey == a ? a + " is shown." : throw new ArgumentException("There is no open tab " + a + ".");
        }));
        commands.Add(new UiCommand("ui.tab.close", "Closes the tab shown, as Ctrl+W does. The first tab stays.", null, null, _ =>
        {
            string? key = tabs.SelectedKey;
            return key != null && tabs.CloseByUser(key) ? key + " is closed." : throw new ArgumentException("This tab stays open.");
        }));
        commands.Add(new UiCommand("ui.sidepanel.cycle", "Steps the side panel through open, narrow strip and hidden, as its button in the title row and Ctrl+B do.", null, null,
            _ => { frame.CycleSidePanel(); return "The side panel is " + frame.SidePanelState + "."; }));
        commands.Add(new UiCommand("ui.error.dismiss", "Hides the red error strip, as its Dismiss button does.", null, null, _ =>
        {
            if (frame.DismissErrorCommand != null)
                frame.DismissErrorCommand.Execute(null);
            else
                frame.ErrorMessage = null;
            return "Done.";
        }));
        commands.Add(new UiCommand("ui.dialog.press", "Answers the question on the screen by pressing one of its buttons.", "button", "the button's words, from dialog in ui.state", Press));

        commands.Add(new UiCommand("ui.theme.list", "Lists the themes and says which one is in use.", null, null, _ => ListThemes()));
        commands.Add(new UiCommand("ui.theme.set", "Changes the theme at once and remembers it, as the theme picker in the bottom row does.", "id", "a theme id from ui.theme.list",
            a => ThemeManager.Instance.SetTheme(a!) ? "The theme is " + a + "." : throw new ArgumentException("There is no theme " + a + ". ui.theme.list shows them.")));
        commands.Add(new UiCommand("ui.tabs.style", "Shows the tabs with two lines or as cards (one line) at once and remembers it, as the Tab style choice in Settings does.", "value", "two-lines or card", a =>
        {
            ThemeManager.Instance.SetTabLook(a == "card" ? TabLook.Card : a == "two-lines" ? TabLook.TwoLines : throw new ArgumentException("Say two-lines or card."));
            return "Done.";
        }));
        commands.Add(new UiCommand("ui.icons.coloured", "Switches coloured icons on or off at once and remembers it, as the box in Settings does.", "value", "on or off", a =>
        {
            ThemeManager.Instance.SetColouredIcons(a == "on" || (a == "off" ? false : throw new ArgumentException("Say on or off.")));
            return "Coloured icons are " + a + ".";
        }));
    }

    /// <summary>
    /// Reads the text a part of the screen shows, one line for each text or box, in the order it is laid out.
    /// </summary>
    /// <param name="root">
    /// The part.
    /// </param>
    /// <returns>
    /// The text; empty when it shows none.
    /// </returns>
    public static string TextOn(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        StringBuilder text = new StringBuilder();
        Read(root, text);
        return text.ToString();
    }

    private static void Read(Visual part, StringBuilder text)
    {
        if (!part.IsVisible)
            return;
        string? own = part switch
        {
            TextBox box => box.PasswordChar == '\0' ? box.Text : "(hidden)",
            TextBlock block => block.Inlines is { Count: > 0 } runs ? runs.Text : block.Text,
            _ => null,
        };
        if (!string.IsNullOrWhiteSpace(own))
            text.AppendLine(own);

        // What a text box is built of is its text again, and its hint.
        if (part is TextBox)
            return;
        List<Visual> children = new List<Visual>(part.GetVisualChildren());
        for (int i = 0; i < children.Count; i++)
            Read(children[i], text);
    }

    private static string Opened(ToolWindows tools, string name) => name + (tools.IsTab(name) ? " is open as a tab." : " is open.");

    private static string State(AppFrame frame, PageTabs tabs, ToolWindows tools)
    {
        JsonArray openTools = new JsonArray();
        for (int i = 0; i < tools.OpenKeys.Count; i++)
        {
            string key = tools.OpenKeys[i];
            openTools.Add((JsonNode)new JsonObject { ["key"] = key, ["place"] = tools.IsTab(key) ? "tab" : "own window" });
        }

        JsonNode? dialog = null;
        if (Dialogs.Open.Count > 0)
        {
            DialogWindow top = Dialogs.Open[Dialogs.Open.Count - 1];
            dialog = new JsonObject { ["heading"] = top.Heading, ["text"] = top.Text, ["buttons"] = Words(top.ButtonWords) };
        }

        JsonObject state = new JsonObject
        {
            ["app"] = frame.AppName,
            ["tabShown"] = tabs.SelectedKey,
            ["tabs"] = Words(tabs.Keys),
            ["tools"] = Words(tools.Names),
            ["openTools"] = openTools,
            ["dialog"] = dialog,
            ["error"] = frame.ErrorMessage,
            ["sidePanel"] = frame.SidePanelState.ToString(),
            ["theme"] = ThemeManager.Instance.ActiveThemeId,
        };
        return state.ToJsonString();
    }

    private static JsonArray Words(IReadOnlyList<string> words)
    {
        JsonArray list = new JsonArray();
        for (int i = 0; i < words.Count; i++)
            list.Add((JsonNode)words[i]);
        return list;
    }

    private static string Press(string? words)
    {
        if (Dialogs.Open.Count == 0)
            throw new ArgumentException("There is no question on the screen.");
        DialogWindow top = Dialogs.Open[Dialogs.Open.Count - 1];
        return top.Press(words!) ? "Pressed " + words + "." : throw new ArgumentException("It has no button " + words + ". Its buttons are: " + string.Join(", ", top.ButtonWords) + ".");
    }

    private static string ListThemes()
    {
        ThemeManager themes = ThemeManager.Instance;
        JsonArray list = new JsonArray();
        for (int i = 0; i < themes.Themes.Count; i++)
            list.Add((JsonNode)new JsonObject { ["id"] = themes.Themes[i].Id, ["name"] = themes.Themes[i].DisplayName, ["light"] = themes.Themes[i].IsLight });
        return new JsonObject { ["inUse"] = themes.ActiveThemeId, ["themes"] = list }.ToJsonString();
    }
}

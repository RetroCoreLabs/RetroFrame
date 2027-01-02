//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The tool windows of an app (log, monitor, debugger ...): one copy of each, in a window of its own or as a tab of the
/// main window, moved between the two with the pop-out button (UI style guide sections 4 and 5).
/// </summary>
/// <remarks>
/// <para>
/// The app registers each tool with a name and a function that makes its window. Nothing in the tool has to know where
/// it is shown: its whole content moves into the tab and back as one unit, and keeps its state. The window itself is kept,
/// hidden, while the tool is a tab, so what the app hangs on its <see cref="TopLevel.Closed"/> event still runs when
/// the tab is closed.
/// </para>
/// <para>
/// Keys a tool listens for must be handled on its content, not on its window: a tab has no window of its own. The
/// content gets the keyboard focus when the tool comes to the front, when it is focusable.
/// </para>
/// <para>
/// A terminal needs every key (UI style guide section 12). Registered with <c>takesAllKeys</c>, its tab switches the
/// main window's shortcuts off while the keyboard is in it, and says so; Right Ctrl alone gives the keys back.
/// </para>
/// </remarks>
public sealed class ToolWindows
{
    private readonly PageTabs _tabs;
    private readonly Window? _owner;
    private readonly List<Kind> _kinds = new List<Kind>();
    private readonly List<OpenTool> _open = new List<OpenTool>();
    private readonly List<string> _asTabs = new List<string>();
    private readonly List<KeyBinding> _shortcutsOff = new List<KeyBinding>();
    private OpenTool? _keysIn;
    private bool _onlyRightCtrl;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolWindows"/> class.
    /// </summary>
    /// <param name="tabs">
    /// The main window's page tabs.
    /// </param>
    /// <param name="owner">
    /// The main window: tool windows stay in front of it and close with it.
    /// </param>
    public ToolWindows(PageTabs tabs, Window? owner)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        _tabs = tabs;
        _owner = owner;
        _tabs.Closed += OnTabClosed;
        _tabs.Selected += key =>
        {
            if (key != null && Find(key) is { IsTab: true } shown)
                GiveKeys(shown);
        };
        _tabs.PopOutRequested += key =>
        {
            if (Find(key) != null)
                PopOut(key);
        };
    }

    /// <summary>
    /// Makes the window of a tool.
    /// </summary>
    /// <param name="number">
    /// 1, or the number of this copy for a tool that may be open several times.
    /// </param>
    /// <returns>
    /// The window, not shown yet.
    /// </returns>
    public delegate Window MakeTool(int number);

    /// <summary>
    /// Hears about a tool.
    /// </summary>
    /// <param name="key">
    /// The tool's key: its name, with a number after the first copy (pad, pad-2).
    /// </param>
    /// <param name="window">
    /// Its window.
    /// </param>
    public delegate void ToolEvent(string key, Window window);

    /// <summary>
    /// Raised once for each tool opened, before it is shown: the place to remember its window's size and position.
    /// </summary>
    public event ToolEvent? Opening;

    /// <summary>
    /// Raised when a tool was closed.
    /// </summary>
    public event ToolEvent? Closed;

    /// <summary>
    /// Raised when a tool became a tab or got its own window back, so the app can remember <see cref="AsTabs"/>.
    /// </summary>
    public event ToolEvent? Moved;

    /// <summary>
    /// Gets the keys of the open tools, in the order they were opened.
    /// </summary>
    public IReadOnlyList<string> OpenKeys
    {
        get
        {
            string[] keys = new string[_open.Count];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = _open[i].Key;
            return keys;
        }
    }

    /// <summary>
    /// Gets the names of every tool there is.
    /// </summary>
    public IReadOnlyList<string> Names
    {
        get
        {
            string[] names = new string[_kinds.Count];
            for (int i = 0; i < names.Length; i++)
                names[i] = _kinds[i].Name;
            return names;
        }
    }

    /// <summary>
    /// Gets or sets the tools that open as a tab, by name, separated by commas: where the user last had them.
    /// </summary>
    public string AsTabs
    {
        get => string.Join(",", _asTabs);
        set
        {
            _asTabs.Clear();
            _asTabs.AddRange((value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }

    /// <summary>
    /// Adds a tool.
    /// </summary>
    /// <param name="name">
    /// Its short name, as the commands use it (packets).
    /// </param>
    /// <param name="title">
    /// Its name on the tab (Packets).
    /// </param>
    /// <param name="icon">
    /// Its line icon (<see cref="LineIcons"/>).
    /// </param>
    /// <param name="make">
    /// Makes its window.
    /// </param>
    /// <param name="several">
    /// True when more than one may be open at once.
    /// </param>
    /// <param name="takesAllKeys">
    /// True for a terminal: as a tab it gets every key, also the main window's shortcuts.
    /// </param>
    public void Register(string name, string title, string icon, MakeTool make, bool several = false, bool takesAllKeys = false)
    {
        ArgumentNullException.ThrowIfNull(make);
        if (KindOf(name) != null)
            throw new InvalidOperationException($"Two tools are called {name}.");
        _kinds.Add(new Kind(name, title, icon, make, several, takesAllKeys));
    }

    /// <summary>
    /// Opens a tool where it last was, or brings it to the front when it is open.
    /// </summary>
    /// <param name="name">
    /// The tool's name, or the key of one that is open.
    /// </param>
    /// <returns>
    /// Its window; hidden when the tool is a tab.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no such tool.
    /// </exception>
    public Window Open(string name)
    {
        OpenTool? tool = Find(name);
        for (int i = _open.Count - 1; tool == null && i >= 0; i--)
        {
            if (_open[i].Kind.Name == name)
                tool = _open[i];
        }

        if (tool == null)
            return OpenNew(NeedKind(name));
        ToFront(tool);
        return tool.Window;
    }

    /// <summary>
    /// Opens one more copy of a tool that may be open several times.
    /// </summary>
    /// <param name="name">
    /// The tool's name.
    /// </param>
    /// <returns>
    /// The new window.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no such tool, or it is open and only one is allowed.
    /// </exception>
    public Window OpenAnother(string name)
    {
        Kind kind = NeedKind(name);
        if (!kind.Several && Find(name) != null)
            throw new ArgumentException($"{kind.Title} is open already, and there is only one of it.");
        return OpenNew(kind);
    }

    /// <summary>
    /// Says whether a tool is open, in either place.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <returns>
    /// True when it is open.
    /// </returns>
    public bool IsOpen(string key) => Find(key) != null;

    /// <summary>
    /// Says whether a tool is a tab of the main window now.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <returns>
    /// True when it is a tab.
    /// </returns>
    public bool IsTab(string key) => Find(key)?.IsTab == true;

    /// <summary>
    /// Gets what an open tool shows, in either place.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <returns>
    /// Its content, or null when it is not open.
    /// </returns>
    public Control? ContentOf(string key) => Find(key)?.Content;

    /// <summary>
    /// Moves an open tool into the main window as a tab.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when it is not open.
    /// </exception>
    public void PutBack(string key)
    {
        OpenTool tool = Need(key);
        if (!tool.IsTab)
        {
            TakeOut(tool.Window, () => tool.Window.Content = null);
            tool.Window.Hide();
            ShowAsTab(tool);
            Remember(tool, true);
        }

        _tabs.Show(key);
    }

    /// <summary>
    /// Moves a tool out of the main window into its own.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when it is not open.
    /// </exception>
    public void PopOut(string key)
    {
        OpenTool tool = Need(key);
        if (tool.IsTab)
        {
            // First, so the tab that closes now is not taken for the user closing the tool.
            tool.IsTab = false;
            TakeOut(TopLevel.GetTopLevel(tool.Frame), () => _tabs.Close(key));
            tool.Window.Content = tool.Frame;
            tool.Button.IsInOwnWindow = true;
            Remember(tool, false);
        }

        ToFront(tool);
    }

    /// <summary>
    /// Closes a tool, wherever it is.
    /// </summary>
    /// <param name="key">
    /// The tool's key.
    /// </param>
    /// <returns>
    /// False when it was not open.
    /// </returns>
    public bool Close(string key)
    {
        OpenTool? tool = Find(key);
        if (tool == null)
            return false;
        tool.Window.Close();
        return true;
    }

    private Window OpenNew(Kind kind)
    {
        // The lowest free number, so the first copy is always plainly the tool's name.
        int number = 1;
        while (Find(KeyOf(kind, number)) != null)
            number++;
        string key = KeyOf(kind, number);
        Window window = kind.Make(number);
        if (window.Content is not Control content)
            throw new InvalidOperationException($"The window of {kind.Title} has no content.");

        PopOutButton button = new PopOutButton { Name = "PopOutButton", IsInOwnWindow = true, HorizontalAlignment = HorizontalAlignment.Right };
        TextBlock keysNote = new TextBlock { Name = "KeysNote", Text = "All keys go to this tool. Right Ctrl gives them back.", IsVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
        keysNote.Classes.Add("small");
        keysNote.Classes.Add("secondary");
        DockPanel inBar = new DockPanel();
        DockPanel.SetDock(button, Dock.Right);
        inBar.Children.Add(button);
        inBar.Children.Add(keysNote);
        Border bar = new Border { Child = inBar, Padding = new Thickness(4, 2), BorderThickness = new Thickness(0, 0, 0, 1), Name = "ToolBar" };
        bar[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("UiPanelBrush");
        bar[!Border.BorderBrushProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("UiLineBrush");
        DockPanel frame = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        window.Content = null;
        frame.Children.Add(bar);
        frame.Children.Add(content);

        OpenTool tool = new OpenTool(key, kind, window, frame, button, number) { Content = content, KeysNote = keysNote };
        window.Opened += (_, _) => GiveKeys(tool);
        if (kind.TakesAllKeys)
        {
            frame.PropertyChanged += (_, e) =>
            {
                if (e.Property == InputElement.IsKeyboardFocusWithinProperty)
                    ShortcutsFollow(tool);
            };
            frame.AddHandler(InputElement.KeyDownEvent, (_, e) => _onlyRightCtrl = e.Key == Key.RightCtrl, RoutingStrategies.Tunnel);
            frame.AddHandler(InputElement.KeyUpEvent, (_, e) =>
            {
                if (tool.IsTab && _onlyRightCtrl && e.Key == Key.RightCtrl)
                    _tabs.FocusTitle(key);
            }, RoutingStrategies.Tunnel);
        }
        button.Click += (_, _) =>
        {
            if (tool.IsTab)
                PopOut(key);
            else
                PutBack(key);
        };
        window.Closed += (_, _) => OnWindowClosed(tool);
        _open.Add(tool);
        Opening?.Invoke(key, window);

        if (_asTabs.Contains(kind.Name))
        {
            ShowAsTab(tool);
        }
        else
        {
            window.Content = frame;
            ToFront(tool);
        }

        return window;
    }

    private static string KeyOf(Kind kind, int number) => number == 1 ? kind.Name : kind.Name + "-" + number;

    private void ShowAsTab(OpenTool tool)
    {
        // The content took what it shows from its window; outside it, it has to be given the same.
        tool.Frame.DataContext = tool.Window.DataContext;
        tool.Button.IsInOwnWindow = false;
        tool.IsTab = true;
        string title = tool.Number == 1 ? tool.Kind.Title : tool.Kind.Title + " " + tool.Number;
        _tabs.Open(tool.Key, title, tool.Frame);
        _tabs.SetIcon(tool.Key, LineIcons.Make(tool.Kind.Icon));
    }

    // Takes the content out of the window it is in and lets that window finish its layout before the content gets a new
    // home. Without it a layout still waiting in the old window finds the content in another window and throws
    // "Attempt to call InvalidateArrange on wrong LayoutManager".
    private static void TakeOut(TopLevel? from, Action remove)
    {
        remove();
        from?.UpdateLayout();
    }

    private void ToFront(OpenTool tool)
    {
        if (tool.IsTab)
        {
            // Showing the tab gives it the keys.
            _tabs.Show(tool.Key);
            if (_owner != null && _owner.IsVisible)
                _owner.Activate();
            return;
        }

        if (!tool.Window.IsVisible)
        {
            if (_owner != null && _owner.IsVisible)
                tool.Window.Show(_owner);
            else
                tool.Window.Show();
        }

        if (tool.Window.WindowState == WindowState.Minimized)
            tool.Window.WindowState = WindowState.Normal;
        tool.Window.Activate();
        GiveKeys(tool);
    }

    // The keyboard goes to the tool's content, once it is laid out in its new place and the windows are done telling who
    // is active: a tool docked straight after it opened lost the focus again to its own window, hidden by then.
    private static void GiveKeys(OpenTool tool)
    {
        if (tool.Content.Focusable)
            tool.Content.Dispatcher.Post(() => tool.Content.Focus(), global::Avalonia.Threading.DispatcherPriority.Background);
    }

    // A tab that takes every key: the main window's shortcuts are off while the keyboard is in it. Avalonia runs a
    // window's key bindings before the focused control sees the key, so the tool cannot keep them away itself.
    private void ShortcutsFollow(OpenTool tool)
    {
        bool keys = tool.IsTab && tool.Frame.IsKeyboardFocusWithin;
        if (keys && _keysIn == null && _owner != null)
        {
            _keysIn = tool;
            tool.KeysNote.IsVisible = true;
            _shortcutsOff.AddRange(_owner.KeyBindings);
            _owner.KeyBindings.Clear();
        }
        else if (!keys && _keysIn == tool)
        {
            _keysIn = null;
            tool.KeysNote.IsVisible = false;
            _owner!.KeyBindings.AddRange(_shortcutsOff);
            _shortcutsOff.Clear();
        }
    }

    private void Remember(OpenTool tool, bool asTab)
    {
        _asTabs.Remove(tool.Kind.Name);
        if (asTab)
            _asTabs.Add(tool.Kind.Name);
        Moved?.Invoke(tool.Key, tool.Window);
    }

    // The user closed the tab: the tool's window closes, and with it everything the app hung on it.
    private void OnTabClosed(string key)
    {
        OpenTool? tool = Find(key);
        if (tool == null || !tool.IsTab)
            return;
        tool.IsTab = false;
        tool.Window.Close();
    }

    private void OnWindowClosed(OpenTool tool)
    {
        if (!_open.Remove(tool))
            return;
        if (tool.IsTab)
        {
            tool.IsTab = false;
            _tabs.Close(tool.Key);
        }

        Closed?.Invoke(tool.Key, tool.Window);
    }

    private OpenTool? Find(string key)
    {
        for (int i = 0; i < _open.Count; i++)
        {
            if (_open[i].Key == key)
                return _open[i];
        }

        return null;
    }

    private OpenTool Need(string key) => Find(key) ?? throw new ArgumentException($"{key} is not open.");

    private Kind? KindOf(string name)
    {
        for (int i = 0; i < _kinds.Count; i++)
        {
            if (_kinds[i].Name == name)
                return _kinds[i];
        }

        return null;
    }

    private Kind NeedKind(string name)
    {
        Kind? kind = KindOf(name);
        if (kind != null)
            return kind;
        throw new ArgumentException($"There is no tool {name}. The tools are: {string.Join(", ", Names)}.");
    }

    private sealed record Kind(string Name, string Title, string Icon, MakeTool Make, bool Several, bool TakesAllKeys);

    private sealed class OpenTool
    {
        public OpenTool(string key, Kind kind, Window window, DockPanel frame, PopOutButton button, int number)
        {
            Key = key;
            Kind = kind;
            Window = window;
            Frame = frame;
            Button = button;
            Number = number;
        }

        public string Key { get; }

        public Kind Kind { get; }

        public Window Window { get; }

        public DockPanel Frame { get; }

        public PopOutButton Button { get; }

        public int Number { get; }

        public required Control Content { get; init; }

        public required TextBlock KeysNote { get; init; }

        public bool IsTab { get; set; }
    }
}

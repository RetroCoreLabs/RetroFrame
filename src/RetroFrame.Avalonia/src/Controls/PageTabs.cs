//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The page tabs above an app's work area: a side panel entry opens its page as a tab, or jumps to it when it is open.
/// </summary>
/// <remarks>
/// Rules (Ronny, 2026-12-02):
///  - one tab per page; opening a page that is open selects its tab.
///  - the first tab can be pinned: it has no close button and is always there (RetroAdmin's Overview).
///  - a tab closes with its close button, a middle click or Ctrl+W; the tab to its left is then shown.
///  - tabs are not remembered between runs.
/// Put this control in <see cref="AppFrame.Work"/>; the page of the selected tab fills the rest of the area.
/// </remarks>
public class PageTabs : UserControl
{
    /// <summary>
    /// Defines the <see cref="SelectedKey"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> SelectedKeyProperty =
        AvaloniaProperty.Register<PageTabs, string?>(nameof(SelectedKey));

    private readonly List<Entry> _tabs = new List<Entry>();
    private readonly StackPanel _row;
    private readonly ContentControl _page;

    // Ctrl+W lives on the window, not on this control: a key binding here fires only while focus is inside the
    // tabs, and after a click in the side panel it is not (the same fault AppFrame's Ctrl+B had).
    private readonly KeyBinding _closeKey;
    private TopLevel? _boundTo;

    /// <summary>
    /// The selected tab changed.
    /// </summary>
    /// <param name="key">
    /// Key of the page now showing, or null when no tab is open.
    /// </param>
    public delegate void SelectionChanged(string? key);

    /// <summary>
    /// Raised when another tab is shown, also after a close.
    /// </summary>
    public event SelectionChanged? Selected;

    /// <summary>
    /// A tab was closed.
    /// </summary>
    /// <param name="key">
    /// Key of the page closed.
    /// </param>
    public delegate void TabClosed(string key);

    /// <summary>
    /// Raised after a tab is closed, before the next tab is shown, so the app can let go of the page.
    /// </summary>
    public event TabClosed? Closed;

    /// <summary>
    /// Asked before a tab is closed, by its close button, a middle click, Ctrl+W or <see cref="Close"/>.
    /// </summary>
    /// <param name="key">
    /// Key of the page about to close.
    /// </param>
    /// <returns>
    /// False to keep the tab, for example while its page asks about unsaved changes.
    /// </returns>
    public delegate bool TabMayClose(string key);

    /// <summary>
    /// Gets or sets what decides whether a tab may close; null lets every tab close.
    /// </summary>
    public TabMayClose? MayClose { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PageTabs"/> class.
    /// </summary>
    public PageTabs()
    {
        _row = new StackPanel { Orientation = Orientation.Horizontal, Name = "TabRow" };
        // Many tabs scroll sideways with the wheel instead of running off the edge; the bar is hidden because it drew
        // over the tab names, and the tab shown is always scrolled into view (Show).
        ScrollViewer rowScroll = new ScrollViewer
        {
            Content = _row,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        };
        Border rowHost = new Border { Child = rowScroll };
        rowHost.Classes.Add("tab-row");
        // The page keeps the frame's usual 24 margin; the tab row runs edge to edge above it. An app that puts the
        // tabs in the frame sets AppFrame.WorkMargin to 0.
        _page = new ContentControl { Name = "TabPage", Margin = new Thickness(24) };
        DockPanel dock = new DockPanel();
        DockPanel.SetDock(rowHost, Dock.Top);
        dock.Children.Add(rowHost);
        dock.Children.Add(_page);
        Content = dock;
        _closeKey = new KeyBinding { Gesture = new KeyGesture(Key.W, KeyModifiers.Control), Command = new CloseCurrent(this) };
    }

    /// <summary>
    /// Gets the key of the page showing, or null when no tab is open.
    /// </summary>
    public string? SelectedKey
    {
        get => GetValue(SelectedKeyProperty);
        private set => SetValue(SelectedKeyProperty, value);
    }

    /// <summary>
    /// Gets or sets the margin round the page showing; 24 unless the app sets another.
    /// </summary>
    public Thickness PageMargin
    {
        get => _page.Margin;
        set => _page.Margin = value;
    }

    /// <summary>
    /// Gets the number of open tabs.
    /// </summary>
    public int Count => _tabs.Count;

    /// <summary>
    /// Opens a page as a tab and shows it; when the page is open already, only shows its tab.
    /// </summary>
    /// <param name="key">
    /// The page's name, unique among the tabs.
    /// </param>
    /// <param name="title">
    /// The text on the tab.
    /// </param>
    /// <param name="page">
    /// The page (a view model or a control); used only when the tab is new.
    /// </param>
    /// <param name="pinned">
    /// True for a tab without a close button that is always there.
    /// </param>
    public void Open(string key, string title, object page, bool pinned = false)
    {
        int at = IndexOf(key);
        if (at < 0)
        {
            Entry e = new Entry(key, page, pinned, MakeTab(key, title, pinned));
            _tabs.Add(e);
            _row.Children.Add(e.Tab);
        }

        Show(key);
    }

    /// <summary>
    /// Closes a tab and shows its left neighbour; a pinned tab or an unknown key is left alone.
    /// </summary>
    /// <param name="key">
    /// The page to close.
    /// </param>
    /// <returns>
    /// True when a tab was closed.
    /// </returns>
    public bool Close(string key)
    {
        int at = IndexOf(key);
        if (at < 0 || _tabs[at].Pinned)
            return false;
        if (MayClose != null && !MayClose(key))
            return false;

        _row.Children.Remove(_tabs[at].Tab);
        _tabs.RemoveAt(at);
        Closed?.Invoke(key);
        if (SelectedKey == key)
        {
            if (_tabs.Count == 0)
                ShowNone();
            else
                Show(_tabs[at > 0 ? at - 1 : 0].Key);
        }

        return true;
    }

    /// <summary>
    /// Closes every tab whose key is not in a list, for example the pages of a module that was switched off.
    /// </summary>
    /// <param name="keep">
    /// Keys allowed to stay open; pinned tabs always stay.
    /// </param>
    public void CloseAllExcept(ICollection<string> keep)
    {
        for (int i = _tabs.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(_tabs[i].Key))
                Close(_tabs[i].Key);
        }
    }

    /// <summary>
    /// Shows an open tab.
    /// </summary>
    /// <param name="key">
    /// The page to show; nothing happens when it is not open.
    /// </param>
    public void Show(string key)
    {
        int at = IndexOf(key);
        if (at < 0)
            return;

        for (int i = 0; i < _tabs.Count; i++)
            _tabs[i].Tab.Classes.Set("chosen", i == at);
        _page.Content = _tabs[at].Page;
        _tabs[at].Tab.BringIntoView();
        SelectedKey = key;
        Selected?.Invoke(key);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _boundTo = TopLevel.GetTopLevel(this);
        _boundTo?.KeyBindings.Add(_closeKey);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _boundTo?.KeyBindings.Remove(_closeKey);
        _boundTo = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void ShowNone()
    {
        _page.Content = null;
        SelectedKey = null;
        Selected?.Invoke(null);
    }

    private int IndexOf(string key)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            if (_tabs[i].Key == key)
                return i;
        }

        return -1;
    }

    // One tab: the title button, and a close button unless pinned. Middle click closes too.
    private Control MakeTab(string key, string title, bool pinned)
    {
        StackPanel tab = new StackPanel { Orientation = Orientation.Horizontal, Name = "Tab_" + key };
        tab.Classes.Add("page-tab");
        // A long title is cut with an ellipsis; the full title is the tooltip.
        TextBlock text = new TextBlock { Text = title, MaxWidth = 200, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis };
        Button pick = new Button { Content = text, Name = "TabTitle_" + key };
        ToolTip.SetTip(pick, title);
        pick.Classes.Add("tab-title");
        pick.Click += (_, _) => Show(key);
        tab.Children.Add(pick);
        if (!pinned)
        {
            Button close = new Button { Content = LineIcons.Make(LineIcons.Close), Name = "TabClose_" + key };
            close.Classes.Add("tab-close");
            ToolTip.SetTip(close, "Close (Ctrl+W)");
            global::Avalonia.Automation.AutomationProperties.SetName(close, "Close " + title);
            close.Click += (_, _) => Close(key);
            tab.Children.Add(close);
        }

        tab.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Middle)
                Close(key);
        };
        return tab;
    }

    private sealed class Entry
    {
        public Entry(string key, object page, bool pinned, Control tab)
        {
            Key = key;
            Page = page;
            Pinned = pinned;
            Tab = tab;
        }

        public string Key { get; }

        public object Page { get; }

        public bool Pinned { get; }

        public Control Tab { get; }
    }

    // Ctrl+W: close the tab showing.
    private sealed class CloseCurrent : System.Windows.Input.ICommand
    {
        private readonly PageTabs _owner;

        public CloseCurrent(PageTabs owner) => _owner = owner;

        public event System.EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            if (_owner.SelectedKey != null)
                _owner.Close(_owner.SelectedKey);
        }
    }
}

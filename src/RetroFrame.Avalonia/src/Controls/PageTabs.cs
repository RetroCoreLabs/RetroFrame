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
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The page tabs above an app's work area: a side panel entry opens its page as a tab, or jumps to it when it is open.
/// </summary>
/// <remarks>
/// Rules (Ronny, 2026-12-02; the standard tab strip for every Retro app, 2026-12-04):
///  - one tab per page; opening a page that is open selects its tab.
///  - the first tab can be pinned: it has no close button and is always there (RetroAdmin's Overview).
///  - a tab closes with its close button, a middle click or Ctrl+W; the tab to its left is then shown.
///  - a tab opened with <c>userCanClose: false</c> has no close button and ignores the middle click and Ctrl+W, but the
///    app can still remove it with <see cref="Close"/> (RetroSchematic: a card's drawn pages, replaced when another card
///    opens; guide section 18).
///  - the chosen tab is a shaped card joined to the page below it, with an accent line; the others are separated
///    by thin lines and show the hover fill. The close button shows on the chosen tab and on a hovered one.
///  - a tab may show a status dot (on, warning, fault) before its title: <see cref="SetStatus"/>.
///  - too many tabs: framed scroll buttons appear at both ends, and the all-tabs button lists every tab.
///  - a new-tab button when <see cref="NewTabRequested"/> has a handler; the app's own buttons go in
///    <see cref="Tools"/>, framed at the right end of the strip.
///  - a tab is dragged along the strip to move it, or down out of the strip to take it out
///    (<see cref="PopOutRequested"/>; the app opens it in its own window).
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

    // How far a tab is dragged below the strip before letting go takes it out.
    private const double PopOutDistance = 48;

    private readonly List<Entry> _tabs = new List<Entry>();
    private readonly StackPanel _row;
    private readonly ScrollViewer _rowScroll;
    private readonly ContentControl _page;
    private readonly Button _scrollBack;
    private readonly Button _scrollOn;
    private readonly Button _allTabs;
    private readonly Button _newTab;
    private readonly ContentControl _tools;

    // A tab being dragged: its key, where the press was, and whether it moved far enough to count as a drag.
    private string? _dragKey;
    private Point _dragStart;
    private bool _dragging;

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
    /// Asks the app for a new tab.
    /// </summary>
    public delegate void NewTab();

    /// <summary>
    /// Raised by the new-tab button; the button is shown only while this has a handler.
    /// </summary>
    public event NewTab? NewTabRequested
    {
        add
        {
            _newTabHandlers += value;
            _newTab.IsVisible = _newTabHandlers != null;
        }

        remove
        {
            _newTabHandlers -= value;
            _newTab.IsVisible = _newTabHandlers != null;
        }
    }

    /// <summary>
    /// Asks the app to take a tab out into a window of its own.
    /// </summary>
    /// <param name="key">
    /// The tab dragged out.
    /// </param>
    public delegate void PopOut(string key);

    /// <summary>
    /// Raised when a tab is dragged down out of the strip and let go; the app opens its page in its own window and
    /// closes the tab. Without a handler, dragging out does nothing.
    /// </summary>
    public event PopOut? PopOutRequested;

    /// <summary>
    /// Fills a tab's right-click menu.
    /// </summary>
    /// <param name="key">
    /// The tab that was right-clicked.
    /// </param>
    /// <param name="items">
    /// The menu's items; add MenuItem and Separator controls. A menu left empty is not shown.
    /// </param>
    public delegate void TabMenu(string key, ItemCollection items);

    /// <summary>
    /// Occurs when a tab is right-clicked (or the menu key is pressed on it), so the app can fill its menu, for example
    /// Pop out, Colour, Close and Close all.
    /// </summary>
    public event TabMenu? TabMenuOpening;

    private TabLook _look = ThemeManager.Instance.TabLook;


    private NewTab? _newTabHandlers;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageTabs"/> class.
    /// </summary>
    public PageTabs()
    {
        _row = new StackPanel { Orientation = Orientation.Horizontal, Name = "TabRow" };

        // Many tabs scroll sideways with the wheel and the framed scroll buttons instead of running off the edge; the
        // bar itself is hidden because it drew over the tab names, and the tab shown is always scrolled into view.
        _rowScroll = new ScrollViewer
        {
            Name = "TabScroll",
            Content = _row,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        };
        _rowScroll.ScrollChanged += (_, _) => ShowScrollButtons();
        _rowScroll.SizeChanged += (_, _) => ShowScrollButtons();

        // When the tabs themselves change width (an icon, a detail line or another look set after Open), the chosen
        // tab is scrolled back into view, so it never ends up outside the strip.
        _row.SizeChanged += (_, _) => KeepChosenInView();
        _scrollBack = StripButton("TabScrollBack", LineIcons.ChevronLeft, "Earlier tabs");
        _scrollBack.Click += (_, _) => _rowScroll.Offset = new Vector(System.Math.Max(0, _rowScroll.Offset.X - 160), 0);
        _scrollOn = StripButton("TabScrollOn", LineIcons.ChevronRight, "Later tabs");
        _scrollOn.Click += (_, _) => _rowScroll.Offset = new Vector(_rowScroll.Offset.X + 160, 0);
        _allTabs = StripButton("TabList", LineIcons.ChevronDown, "All tabs");
        _allTabs.Click += (_, _) => ShowTabList();
        _newTab = StripButton("TabNew", LineIcons.Plus, "New tab");
        _newTab.IsVisible = false;
        _newTab.Click += (_, _) => _newTabHandlers?.Invoke();
        _tools = new ContentControl { Name = "TabTools", VerticalAlignment = VerticalAlignment.Center, IsVisible = false };

        // Scroll back, the tabs, scroll on, then the strip's own buttons and the app's, framed together at the end.
        StackPanel end = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        end.Children.Add(_scrollOn);
        end.Children.Add(_allTabs);
        end.Children.Add(_newTab);
        end.Children.Add(_tools);
        Border endFrame = new Border { Child = end };
        endFrame.Classes.Add("tab-strip-end");
        Grid strip = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(_rowScroll, 1);
        Grid.SetColumn(endFrame, 2);
        strip.Children.Add(_scrollBack);
        strip.Children.Add(_rowScroll);
        strip.Children.Add(endFrame);

        Border rowHost = new Border { Child = strip };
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
        ShowScrollButtons();
    }

    /// <summary>
    /// Gets or sets whether the strip shows its own all-tabs button (the arrow that lists every tab). True by default.
    /// An app with a list of its own that covers more (RetroTerm's lists popped-out windows too) turns it off, so the
    /// row does not carry two buttons for one job (Ronny, 10 December 2026).
    /// </summary>
    public bool ShowTabListButton
    {
        get => _allTabs.IsVisible;
        set => _allTabs.IsVisible = value;
    }

    /// <summary>
    /// Gets or sets the app's own buttons for the strip (a menu, a layout switch), shown framed at its right end.
    /// </summary>
    public Control? Tools
    {
        get => _tools.Content as Control;
        set
        {
            _tools.Content = value;
            _tools.IsVisible = value != null;
        }
    }

    /// <summary>
    /// Gets the keys of the open tabs, in the order shown.
    /// </summary>
    public IReadOnlyList<string> Keys
    {
        get
        {
            List<string> keys = new List<string>(_tabs.Count);
            for (int i = 0; i < _tabs.Count; i++)
                keys.Add(_tabs[i].Key);
            return keys;
        }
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
    /// Gets how the tabs look (UI style guide section 1, Ronny 2026-12-04): two lines (the default; the icon in a
    /// small rounded square, the name over the detail line) or card (icon and name on one line, no detail line).
    /// </summary>
    /// <remarks>
    /// Every strip follows the ONE shared Tab style setting in Settings, Appearance (the theme manager's
    /// <see cref="ThemeManager.TabLook"/>, changed with <see cref="ThemeManager.SetTabLook"/>). An app cannot give a
    /// strip a look of its own: Ronny decided on 2026-12-05 that the setter is removed, so no app can override it.
    /// </remarks>
    public TabLook Look => _look;

    /// <summary>
    /// Gets the last right-click menu shown on a tab, for a test or an MCP command that answers it; null before any.
    /// </summary>
    public ContextMenu? LastMenu { get; private set; }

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
    /// <param name="userCanClose">
    /// False for a tab the user cannot close (no close button, middle click and Ctrl+W do nothing) but the app can
    /// remove with <see cref="Close"/>; used only when the tab is new.
    /// </param>
    public void Open(string key, string title, object page, bool pinned = false, bool userCanClose = true)
    {
        int at = IndexOf(key);
        if (at < 0)
        {
            Entry e = MakeTab(key, title, page, pinned, userCanClose);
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
    /// Closes a tab the way the user does (middle click, Ctrl+W): a tab opened with <c>userCanClose: false</c> stays.
    /// </summary>
    /// <param name="key">
    /// The page to close.
    /// </param>
    /// <returns>
    /// True when a tab was closed.
    /// </returns>
    public bool CloseByUser(string key)
    {
        int at = IndexOf(key);
        if (at < 0 || !_tabs[at].UserCanClose)
            return false;
        return Close(key);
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
        {
            // The frame takes the card shape, the panel inside it the chosen title colours.
            _tabs[i].Tab.Classes.Set("chosen", i == at);
            ((Border)_tabs[i].Tab).Child!.Classes.Set("chosen", i == at);
        }
        _page.Content = _tabs[at].Page;
        _tabs[at].Tab.BringIntoView();

        // A tab just added has no place yet, so it is brought into view again once the strip is laid out.
        Control shown = _tabs[at].Tab;
        shown.Dispatcher.Post(() => shown.BringIntoView(), global::Avalonia.Threading.DispatcherPriority.Loaded);
        SelectedKey = key;
        Selected?.Invoke(key);
    }

    /// <summary>
    /// Shows a status dot before a tab's title: on, warning or fault; none hides it.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <param name="status">
    /// The state to show.
    /// </param>
    public void SetStatus(string key, ItemStatus status)
    {
        int at = IndexOf(key);
        if (at < 0)
            return;
        ItemTile.SetDot(_tabs[at].Dot, status);
        _tabs[at].Dot.IsVisible = status != ItemStatus.None;
    }

    /// <summary>
    /// Changes a tab's title, for example when a connection opens or closes; the tooltip and the all-tabs list follow.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <param name="title">
    /// The new title.
    /// </param>
    public void SetTitle(string key, string title)
    {
        int at = IndexOf(key);
        if (at < 0)
            return;
        Entry e = _tabs[at];
        e.Text.Text = title;
        ToolTip.SetTip(e.Pick, title);
        if (e.CloseButton != null)
            e.CloseButton.Title = title;
    }

    /// <summary>
    /// Shows a second, smaller line under a tab's title, such as "Connected, 9600 baud"; null or empty takes it away.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <param name="detail">
    /// The line; it may change at any time.
    /// </param>
    public void SetDetail(string key, string? detail)
    {
        int at = IndexOf(key);
        if (at < 0)
            return;
        _tabs[at].Detail.Text = detail;
        ShowLook(_tabs[at]);
    }

    /// <summary>
    /// Shows a small icon before a tab's title, such as a gear on a settings tab; null takes it away.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <param name="icon">
    /// The icon, for example from <see cref="LineIcons.Make"/>; drawn in the tab's text colour.
    /// </param>
    public void SetIcon(string key, Control? icon)
    {
        int at = IndexOf(key);
        if (at < 0)
            return;
        _tabs[at].Icon.Content = icon;
        // An item tile brings its own ground.
        _tabs[at].Icon.Classes.Set("tile", icon is ItemTile);
        ShowLook(_tabs[at]);
    }

    /// <summary>
    /// Moves a tab to another place in the strip, as dragging it does.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <param name="index">
    /// Its new place, counted from 0; a pinned first tab stays first.
    /// </param>
    public void Move(string key, int index)
    {
        int at = IndexOf(key);
        if (at < 0 || _tabs[at].Pinned)
            return;
        int first = _tabs.Count > 0 && _tabs[0].Pinned ? 1 : 0;
        index = System.Math.Clamp(index, first, _tabs.Count - 1);
        if (index == at)
            return;
        Entry e = _tabs[at];
        _tabs.RemoveAt(at);
        _tabs.Insert(index, e);
        _row.Children.Remove(e.Tab);
        _row.Children.Insert(index, e.Tab);
    }

    /// <summary>
    /// Gives a tab's title the keyboard focus, so the keys go to the app and no longer to the page.
    /// </summary>
    /// <param name="key">
    /// The tab; nothing happens when it is not open.
    /// </param>
    public void FocusTitle(string key)
    {
        int at = IndexOf(key);
        if (at >= 0)
            _tabs[at].Pick.Focus();
    }

    /// <summary>
    /// Takes a tab out, as dragging it down out of the strip does: asks the app through
    /// <see cref="PopOutRequested"/>.
    /// </summary>
    /// <param name="key">
    /// The tab.
    /// </param>
    /// <returns>
    /// True when the app was asked.
    /// </returns>
    public bool RequestPopOut(string key)
    {
        int at = IndexOf(key);
        if (at < 0 || _tabs[at].Pinned || PopOutRequested == null)
            return false;
        PopOutRequested(key);
        return true;
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _boundTo = TopLevel.GetTopLevel(this);
        _boundTo?.KeyBindings.Add(_closeKey);

        // The shared tab style (Settings, Appearance) is followed while on screen.
        ThemeManager.Instance.Applied -= OnThemeApplied;
        ThemeManager.Instance.Applied += OnThemeApplied;
        OnThemeApplied(string.Empty);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _boundTo?.KeyBindings.Remove(_closeKey);
        _boundTo = null;
        ThemeManager.Instance.Applied -= OnThemeApplied;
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

    // A small framed button of the strip itself: scroll, all tabs, new tab.
    private static Button StripButton(string name, string icon, string tip)
    {
        Button b = new Button { Name = name, Content = LineIcons.Make(icon) };
        b.Classes.Add("icon-button");
        b.Classes.Add("tab-strip-button");
        ToolTip.SetTip(b, tip);
        global::Avalonia.Automation.AutomationProperties.SetName(b, tip);
        return b;
    }

    // The scroll buttons only while the tabs do not fit, and each only when it has somewhere to go.
    private void ShowScrollButtons()
    {
        bool overflow = _rowScroll.Extent.Width > _rowScroll.Viewport.Width + 0.5;
        _scrollBack.IsVisible = overflow;
        _scrollOn.IsVisible = overflow;
        _scrollBack.IsEnabled = _rowScroll.Offset.X > 0.5;
        _scrollOn.IsEnabled = _rowScroll.Offset.X + _rowScroll.Viewport.Width < _rowScroll.Extent.Width - 0.5;
    }

    // Every open tab in a list under the all-tabs button; the chosen one is ticked.
    private void ShowTabList()
    {
        MenuFlyout list = new MenuFlyout();
        for (int i = 0; i < _tabs.Count; i++)
        {
            string key = _tabs[i].Key;
            MenuItem item = new MenuItem { Header = _tabs[i].Title, Name = "TabListItem_" + key };
            if (key == SelectedKey)
                item.Icon = LineIcons.Make(LineIcons.Check);
            item.Click += (_, _) => Show(key);
            list.Items.Add(item);
        }

        list.ShowAt(_allTabs);
    }

    // One tab: a shaped frame holding the status dot, an icon, the title button and a close button unless pinned.
    // Middle click closes; right click asks the app for a menu; dragging along the strip moves it, dragging down out
    // of the strip takes it out.
    private Entry MakeTab(string key, string title, object page, bool pinned, bool userCanClose)
    {
        StackPanel tab = new StackPanel { Orientation = Orientation.Horizontal };
        tab.Classes.Add("page-tab");
        tab.Classes.Add("tab-host");
        global::Avalonia.Controls.Shapes.Ellipse dot = new global::Avalonia.Controls.Shapes.Ellipse { IsVisible = false, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Name = "TabDot_" + key };
        dot.Classes.Add("status-dot");
        tab.Children.Add(dot);
        ContentControl icon = new ContentControl { IsVisible = false, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Name = "TabIcon_" + key };
        tab.Children.Add(icon);

        // A long title is cut with an ellipsis; the full title is the tooltip.
        TextBlock text = new TextBlock { Text = title, MaxWidth = 200, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis };
        // The optional second line under the title (UI style guide: two-line tabs), smaller and quieter.
        TextBlock detail = new TextBlock { IsVisible = false, MaxWidth = 200, FontSize = 11, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis, Name = "TabDetail_" + key };
        detail.Classes.Add("tab-detail");
        StackPanel lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        lines.Children.Add(text);
        lines.Children.Add(detail);
        Button pick = new Button { Content = lines, Name = "TabTitle_" + key };
        ToolTip.SetTip(pick, title);
        pick.Classes.Add("tab-title");
        pick.Click += (_, _) =>
        {
            if (!_dragging)
                Show(key);
        };
        tab.Children.Add(pick);
        TabCloseButton? close = null;
        if (!pinned && userCanClose)
        {
            close = new TabCloseButton { Name = "TabClose_" + key, Title = title };
            close.Click += (_, _) => Close(key);
            tab.Children.Add(close);
        }

        Border frame = new Border { Child = tab, Name = "Tab_" + key };
        frame.Classes.Add("page-tab-frame");
        frame.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Middle)
                CloseByUser(key);
        };
        frame.ContextRequested += (_, e) =>
        {
            e.Handled = OpenMenu(key, frame);
        };
        if (!pinned)
        {
            frame.AddHandler(PointerPressedEvent, (_, e) => StartDrag(key, e), RoutingStrategies.Tunnel);
            frame.AddHandler(PointerMovedEvent, (_, e) => DragOver(key, e), RoutingStrategies.Tunnel);
            frame.AddHandler(PointerReleasedEvent, (_, e) => EndDrag(key, e), RoutingStrategies.Tunnel);
        }

        Entry made = new Entry(key, page, pinned, frame, dot, icon, pick, text, close) { Detail = detail, UserCanClose = userCanClose };
        ShowLook(made);
        return made;
    }

    // Scrolls the chosen tab into view once layout has settled.
    private void KeepChosenInView()
    {
        int at = SelectedKey != null ? IndexOf(SelectedKey) : -1;
        if (at < 0)
            return;
        Control shown = _tabs[at].Tab;
        shown.Dispatcher.Post(() => shown.BringIntoView(), global::Avalonia.Threading.DispatcherPriority.Loaded);
    }

    // The shared setting changed (it is saved with the theme choice): follow it.
    private void OnThemeApplied(string themeId)
    {
        if (ThemeManager.Instance.TabLook != _look)
            UseLook(ThemeManager.Instance.TabLook);
    }

    private void UseLook(TabLook look)
    {
        _look = look;
        for (int i = 0; i < _tabs.Count; i++)
            ShowLook(_tabs[i]);
    }

    // Shows a tab in the chosen look: the icon boxed or plain, the detail line only with two lines.
    private void ShowLook(Entry e)
    {
        bool two = _look == TabLook.TwoLines;
        e.Icon.IsVisible = e.Icon.Content != null;
        e.Icon.Classes.Set("tab-icon-box", two);
        e.Detail.IsVisible = two && !string.IsNullOrEmpty(e.Detail.Text);
    }

    // Asks the app to fill the tab's menu and shows it; true when there was a menu.
    private bool OpenMenu(string key, Control frame)
    {
        TabMenu? fill = TabMenuOpening;
        if (fill == null)
            return false;
        ContextMenu menu = new ContextMenu { Name = "TabMenu_" + key };
        fill(key, menu.Items);
        if (menu.Items.Count == 0)
            return false;
        menu.Open(frame);
        LastMenu = menu;
        return true;
    }

    private void StartDrag(string key, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        _dragKey = key;
        _dragStart = e.GetPosition(this);
        _dragging = false;
    }

    // Along the strip: the tab takes the place of the tab under the pointer.
    private void DragOver(string key, PointerEventArgs e)
    {
        if (_dragKey != key)
            return;
        Point now = e.GetPosition(this);
        if (!_dragging && System.Math.Abs(now.X - _dragStart.X) < 6 && System.Math.Abs(now.Y - _dragStart.Y) < 6)
            return;
        _dragging = true;
        Point inRow = e.GetPosition(_row);
        for (int i = 0; i < _tabs.Count; i++)
        {
            Rect r = _tabs[i].Tab.Bounds;
            if (_tabs[i].Key != key && inRow.X >= r.X && inRow.X < r.Right)
            {
                Move(key, i);
                break;
            }
        }
    }

    private void EndDrag(string key, PointerReleasedEventArgs e)
    {
        if (_dragKey != key)
            return;
        bool dragged = _dragging;
        _dragKey = null;
        if (dragged && e.GetPosition(_row).Y > _row.Bounds.Height + PopOutDistance)
            RequestPopOut(key);

        // The click that ends a drag must not also choose the tab; it is let through again after this event.
        Dispatcher.Post(() => _dragging = false);
    }

    private sealed class Entry
    {
        public Entry(string key, object page, bool pinned, Control tab, global::Avalonia.Controls.Shapes.Ellipse dot, ContentControl icon, Button pick, TextBlock text, TabCloseButton? close)
        {
            Key = key;
            Page = page;
            Pinned = pinned;
            Tab = tab;
            Dot = dot;
            Icon = icon;
            Pick = pick;
            Text = text;
            CloseButton = close;
        }

        public string Title => Text.Text ?? Key;

        public ContentControl Icon { get; }

        public TextBlock Detail { get; init; } = new TextBlock();

        public Button Pick { get; }

        public TextBlock Text { get; }

        public TabCloseButton? CloseButton { get; }

        public global::Avalonia.Controls.Shapes.Ellipse Dot { get; }

        public string Key { get; }

        public object Page { get; }

        public bool Pinned { get; }

        // False when only the app may remove the tab (no close button, no middle click, no Ctrl+W).
        public bool UserCanClose { get; init; } = true;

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
                _owner.CloseByUser(_owner.SelectedKey);
        }
    }
}

/// <summary>
/// How the tabs of a <see cref="PageTabs"/> strip look.
/// </summary>
public enum TabLook
{
    /// <summary>
    /// The default: the icon in a small rounded square, the name over a smaller detail line.
    /// </summary>
    TwoLines,

    /// <summary>
    /// Icon and name on one line; no detail line.
    /// </summary>
    Card,
}

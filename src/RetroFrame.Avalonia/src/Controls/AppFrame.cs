//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The main-window layout of every Retro app: title row, side panel with three states, error strip, work area and
/// bottom row.
/// </summary>
/// <remarks>
/// <para><b>What it draws (UI style guide section 2)</b></para>
/// Layout, top to bottom:
///  - Title row: the side-panel button, the app icon and name, then the app's own controls on the right
///    (<see cref="TitleRight"/>).
///  - Side panel (<see cref="SidePanel"/>): open 240, narrow strip 48 or hidden; the side-panel button and Ctrl+B
///    cycle the three, the arrows at the panel's top make it a strip and open it again. The open panel's edge can be dragged (<see cref="SidePanelWidth"/>); a frame made narrower than
///    600 moves an open panel to the strip by itself. <see cref="SideNavItem"/> entries switch between full name and badge by themselves.
///  - Tool row (<see cref="ToolRow"/>, section 18, editor apps): under the title row, usually a <see cref="ToolRow"/>
///    control with named groups; hidden while empty.
///  - Right panel (<see cref="RightPanel"/>, section 18): a second side panel on the right with the same three states
///    (<see cref="RightPanelState"/>) and a drag edge (<see cref="RightPanelWidth"/>); hidden while empty.
///  - Error strip: red, at the top of the work area, shown while <see cref="ErrorMessage"/> has text; its Dismiss
///    button raises <see cref="ErrorDismissed"/> (section 7: errors never go in the bottom row).
///  - Work area: <see cref="Work"/>.
///  - Bottom row: Settings (when <see cref="SettingsCommand"/> is set) and the theme picker on the left, then the
///    app's own tools (<see cref="BottomTools"/>), one status text (<see cref="StatusText"/>), and on the right the
///    live status lights, MCP and version (<see cref="BottomRight"/>).
/// An app puts this as its main window's content and fills the slots; it builds none of the frame itself.
/// </remarks>
public sealed class AppFrame : UserControl
{
    /// <summary>
    /// The side panel's width while open (section 2).
    /// </summary>
    public const double OpenWidth = 240;

    /// <summary>
    /// The side panel's width as a narrow strip (section 2).
    /// </summary>
    public const double NarrowWidth = 48;

    /// <summary>
    /// The narrowest an open side panel can be; dragging its edge below this snaps to the strip (section 2).
    /// </summary>
    public const double SmallestOpenWidth = 120;

    /// <summary>
    /// A frame made narrower than this moves an open side panel to the strip by itself (section 2).
    /// </summary>
    public const double AutoNarrowBelow = 600;

    /// <summary>
    /// The right panel's first width while open (section 18).
    /// </summary>
    public const double RightOpenWidth = 280;

    /// <summary>
    /// Defines the <see cref="ToolRow"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> ToolRowProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(ToolRow));

    /// <summary>
    /// Defines the <see cref="RightPanel"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> RightPanelProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(RightPanel));

    /// <summary>
    /// Defines the <see cref="RightPanelState"/> property.
    /// </summary>
    public static readonly StyledProperty<SidePanelState> RightPanelStateProperty =
        AvaloniaProperty.Register<AppFrame, SidePanelState>(nameof(RightPanelState), SidePanelState.Open,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="RightPanelWidth"/> property.
    /// </summary>
    public static readonly StyledProperty<double> RightPanelWidthProperty =
        AvaloniaProperty.Register<AppFrame, double>(nameof(RightPanelWidth), RightOpenWidth,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
            coerce: (_, width) => double.IsFinite(width) ? Math.Max(width, SmallestOpenWidth) : RightOpenWidth);

    /// <summary>
    /// Defines the <see cref="AppName"/> property.
    /// </summary>
    public static readonly StyledProperty<string> AppNameProperty =
        AvaloniaProperty.Register<AppFrame, string>(nameof(AppName), string.Empty);

    /// <summary>
    /// Defines the <see cref="AppIcon"/> property.
    /// </summary>
    public static readonly StyledProperty<IImage?> AppIconProperty =
        AvaloniaProperty.Register<AppFrame, IImage?>(nameof(AppIcon));

    /// <summary>
    /// Defines the <see cref="TitleRight"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> TitleRightProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(TitleRight));

    /// <summary>
    /// Defines the <see cref="TitleSubject"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> TitleSubjectProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(TitleSubject));

    /// <summary>
    /// Defines the <see cref="TitleMenu"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> TitleMenuProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(TitleMenu));

    /// <summary>
    /// Defines the <see cref="KeyRow"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> KeyRowProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(KeyRow));

    /// <summary>
    /// Defines the <see cref="WorkMargin"/> property.
    /// </summary>
    public static readonly StyledProperty<Thickness> WorkMarginProperty =
        AvaloniaProperty.Register<AppFrame, Thickness>(nameof(WorkMargin), new Thickness(24));

    /// <summary>
    /// Defines the <see cref="SidePanel"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> SidePanelProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(SidePanel));

    /// <summary>
    /// Defines the <see cref="SidePanelState"/> property.
    /// </summary>
    public static readonly StyledProperty<SidePanelState> SidePanelStateProperty =
        AvaloniaProperty.Register<AppFrame, SidePanelState>(nameof(SidePanelState), SidePanelState.Open,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="SidePanelWidth"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SidePanelWidthProperty =
        AvaloniaProperty.Register<AppFrame, double>(nameof(SidePanelWidth), OpenWidth,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
            coerce: (_, width) => double.IsFinite(width) ? Math.Max(width, SmallestOpenWidth) : OpenWidth);

    /// <summary>
    /// Defines the <see cref="SidePanelSummary"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> SidePanelSummaryProperty =
        AvaloniaProperty.Register<AppFrame, string?>(nameof(SidePanelSummary));

    /// <summary>
    /// Defines the <see cref="Work"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> WorkProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(Work));

    /// <summary>
    /// Defines the <see cref="ErrorMessage"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AppFrame, string?>(nameof(ErrorMessage));

    /// <summary>
    /// Defines the <see cref="DismissErrorCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> DismissErrorCommandProperty =
        AvaloniaProperty.Register<AppFrame, ICommand?>(nameof(DismissErrorCommand));

    /// <summary>
    /// Defines the <see cref="SettingsCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> SettingsCommandProperty =
        AvaloniaProperty.Register<AppFrame, ICommand?>(nameof(SettingsCommand));

    /// <summary>
    /// Defines the <see cref="BottomTools"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> BottomToolsProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(BottomTools));

    /// <summary>
    /// Defines the <see cref="StatusText"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> StatusTextProperty =
        AvaloniaProperty.Register<AppFrame, string?>(nameof(StatusText));

    /// <summary>
    /// Defines the <see cref="BottomRight"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> BottomRightProperty =
        AvaloniaProperty.Register<AppFrame, object?>(nameof(BottomRight));

    /// <summary>
    /// Defines the <see cref="SelectedNavKey"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> SelectedNavKeyProperty =
        AvaloniaProperty.Register<AppFrame, string?>(nameof(SelectedNavKey));

    /// <summary>
    /// Defines the <see cref="CycleKeyEnabled"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> CycleKeyEnabledProperty =
        AvaloniaProperty.Register<AppFrame, bool>(nameof(CycleKeyEnabled), true);

    private readonly Border _side;
    private readonly Border _edge;
    private readonly ScrollViewer _sideScroll;
    private readonly Button _shrink;
    private readonly Button _widen;
    private readonly Button _summary;
    private readonly Border _errorStrip;
    private readonly SelectableTextBlock _errorText;
    private readonly Button _settings;
    private readonly Image _icon;
    private readonly TextBlock _name;
    private readonly ContentControl _subject;
    private readonly ContentControl _keyRow;
    private readonly KeyBinding _cycleKey;
    private readonly ContentControl _toolRow;
    private readonly Border _right;
    private readonly Border _rightEdge;
    private readonly Button _rightShrink;
    private readonly Button _rightWiden;

    // True while the edge of the right panel is dragged.
    private bool _rightDragging;
    private TopLevel? _keyOwner;

    // True while the edge of the side panel is dragged.
    private bool _dragging;

    // True while the panel is a strip only because the frame is narrow; the user's own choice was open.
    private bool _autoNarrow;

    // True while the frame itself changes the state, so that is not taken for the user's choice.
    private bool _changingState;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppFrame"/> class.
    /// </summary>
    public AppFrame()
    {
        // ---- Title row ----
        Button panelButton = new Button { Content = LineIcons.Make(LineIcons.SidePanel), Name = "SidePanelButton" };
        panelButton.Classes.Add("icon");
        ToolTip.SetTip(panelButton, "Side panel (Ctrl+B)");
        AutomationProperties.SetName(panelButton, "Side panel");
        panelButton.Click += (_, _) => CycleSidePanel();

        // No icon given: hidden, so there is no gap where it would be (OnPropertyChanged).
        Image icon = new Image { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
        _icon = icon;
        icon[!Image.SourceProperty] = this[!AppIconProperty];
        TextBlock name = new TextBlock { Name = "AppName", FontSize = 15, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        name[!TextBlock.TextProperty] = this[!AppNameProperty];
        _name = name;
        // What is being worked on (a server, a session); it replaces the app's icon and name, which the window's own
        // title bar already shows (section 2).
        _subject = new ContentControl { Name = "TitleSubject", VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
        _subject[!ContentProperty] = this[!TitleSubjectProperty];
        // The app's menu, right after its name (section 1: "the menu" follows the app name).
        ContentControl titleMenu = new ContentControl { Name = "TitleMenu", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        titleMenu[!ContentProperty] = this[!TitleMenuProperty];
        StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        left.Children.Add(panelButton);
        left.Children.Add(icon);
        left.Children.Add(name);
        left.Children.Add(_subject);
        left.Children.Add(titleMenu);
        ContentControl titleRight = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        titleRight[!ContentProperty] = this[!TitleRightProperty];
        Grid titleGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(titleRight, 2);
        titleGrid.Children.Add(left);
        titleGrid.Children.Add(titleRight);
        Border title = new Border { Child = titleGrid, Name = "TitleRow" };
        title.Classes.Add("title-row");

        // ---- Side panel ----
        ContentControl sideContent = new ContentControl();
        sideContent[!ContentProperty] = this[!SidePanelProperty];
        _sideScroll = new ScrollViewer { Content = sideContent, HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

        // "<<" in the panel's header and ">>" at the top of the strip (section 3).
        _shrink = PanelArrow(LineIcons.ChevronsLeft, "SidePanelShrink", "Make the side panel narrow", HorizontalAlignment.Right);
        _shrink.Click += (_, _) => SidePanelState = SidePanelState.Narrow;
        _widen = PanelArrow(LineIcons.ChevronsRight, "SidePanelWiden", "Open the side panel", HorizontalAlignment.Center);
        _widen.Click += (_, _) => SidePanelState = SidePanelState.Open;
        DockPanel sideParts = new DockPanel();
        DockPanel.SetDock(_shrink, Dock.Top);
        DockPanel.SetDock(_widen, Dock.Top);
        sideParts.Children.Add(_shrink);
        sideParts.Children.Add(_widen);
        sideParts.Children.Add(_sideScroll);
        _side = new Border { Child = sideParts, Name = "SidePanelHost", Width = OpenWidth };
        _side.Classes.Add("side-panel");

        // ---- Right panel (section 18): the same three states as the left one, mirrored ----
        ContentControl rightContent = new ContentControl();
        rightContent[!ContentProperty] = this[!RightPanelProperty];
        ScrollViewer rightScroll = new ScrollViewer { Content = rightContent, HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        _rightShrink = PanelArrow(LineIcons.ChevronsRight, "RightPanelShrink", "Make the right panel narrow", HorizontalAlignment.Left);
        _rightShrink.Click += (_, _) => RightPanelState = SidePanelState.Narrow;
        _rightWiden = PanelArrow(LineIcons.ChevronsLeft, "RightPanelWiden", "Open the right panel", HorizontalAlignment.Center);
        _rightWiden.Click += (_, _) => RightPanelState = SidePanelState.Open;
        DockPanel rightParts = new DockPanel();
        DockPanel.SetDock(_rightShrink, Dock.Top);
        DockPanel.SetDock(_rightWiden, Dock.Top);
        rightParts.Children.Add(_rightShrink);
        rightParts.Children.Add(_rightWiden);
        rightParts.Children.Add(rightScroll);
        _right = new Border { Child = rightParts, Name = "RightPanelHost", Width = RightOpenWidth, IsVisible = false };
        _right.Classes.Add("side-panel");
        _right.Classes.Add("right-panel");

        // ---- Error strip and work area ----
        _errorText = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        _errorText.Classes.Add("fault-text");
        Button dismiss = new Button { Content = "Dismiss", Name = "DismissError", Margin = new Thickness(12, 0, 0, 0) };
        dismiss.Click += OnDismissClick;
        Grid errorGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(dismiss, 1);
        errorGrid.Children.Add(_errorText);
        errorGrid.Children.Add(dismiss);
        _errorStrip = new Border { Child = errorGrid, Name = "ErrorStrip", IsVisible = false };
        _errorStrip.Classes.Add("error-strip");

        ContentControl work = new ContentControl { Name = "WorkArea", HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        work[!ContentProperty] = this[!WorkProperty];
        work[!MarginProperty] = this[!WorkMarginProperty];
        DockPanel workArea = new DockPanel();
        DockPanel.SetDock(_errorStrip, Dock.Top);
        workArea.Children.Add(_errorStrip);
        workArea.Children.Add(work);

        Grid middle = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(workArea, 1);
        Grid.SetColumn(_right, 2);
        middle.Children.Add(_side);
        middle.Children.Add(workArea);
        middle.Children.Add(_right);

        // The open right panel's edge, over its left border.
        _rightEdge = new Border
        {
            Name = "RightPanelEdge",
            Width = 6,
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsVisible = false,
            Cursor = new Cursor(StandardCursorType.SizeWestEast),
        };
        Grid.SetColumn(_rightEdge, 2);
        _rightEdge.PointerPressed += OnRightEdgePressed;
        _rightEdge.PointerMoved += OnRightEdgeMoved;
        _rightEdge.PointerReleased += (_, e) =>
        {
            e.Pointer.Capture(null);
            EndRightDrag();
        };
        _rightEdge.PointerCaptureLost += (_, _) => EndRightDrag();
        middle.Children.Add(_rightEdge);

        // The open panel's edge, over its right border: drag it, or double-click it to go back to the first width.
        _edge = new Border
        {
            Name = "SidePanelEdge",
            Width = 6,
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Right,
            Cursor = new Cursor(StandardCursorType.SizeWestEast),
        };
        _edge.PointerPressed += OnEdgePressed;
        _edge.PointerMoved += OnEdgeMoved;
        _edge.PointerReleased += OnEdgeReleased;
        _edge.PointerCaptureLost += (_, _) => EndDrag();
        middle.Children.Add(_edge);

        // ---- Bottom row ----
        _settings = new Button { Content = LineIcons.Make(LineIcons.Gear), Name = "SettingsButton", IsVisible = false };
        _settings.Classes.Add("icon");
        ToolTip.SetTip(_settings, "Settings");
        AutomationProperties.SetName(_settings, "Settings");
        _settings[!Button.CommandProperty] = this[!SettingsCommandProperty];
        ThemePickerButton picker = new ThemePickerButton { Name = "ThemePicker", VerticalAlignment = VerticalAlignment.Center };
        ThemePicker = picker;

        // "+ New theme" and "Edit themes..." in the picker: the app's handler if it has one, otherwise the Settings
        // command, since the theme editor is in Settings, Appearance.
        picker.EditThemesRequested += () =>
        {
            ThemeChoices.EditThemes? handler = EditThemesRequested;
            if (handler != null)
            {
                handler();
                return;
            }

            System.Windows.Input.ICommand? settings = SettingsCommand;
            if (settings != null && settings.CanExecute(SettingsTab.AppearanceTitle))
                settings.Execute(SettingsTab.AppearanceTitle);
        };
        ContentControl tools = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        tools[!ContentProperty] = this[!BottomToolsProperty];
        StackPanel toolRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        toolRow.Children.Add(_settings);
        toolRow.Children.Add(picker);
        toolRow.Children.Add(tools);

        // Selectable: the status text is where an app says what went wrong, and a person must be able to drag over
        // it and copy it (Ctrl+C) to pass it on.
        SelectableTextBlock status = new SelectableTextBlock { Name = "StatusText", Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        status[!TextBlock.TextProperty] = this[!StatusTextProperty];
        ContentControl right = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        right[!ContentProperty] = this[!BottomRightProperty];

        // Stands in for a hidden side panel; a click opens the panel (section 2).
        _summary = new Button { Name = "SidePanelSummary", IsVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        ToolTip.SetTip(_summary, "Open the side panel");
        _summary.Click += (_, _) => SidePanelState = SidePanelState.Open;
        Grid bottomGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto") };
        Grid.SetColumn(status, 1);
        Grid.SetColumn(_summary, 2);
        Grid.SetColumn(right, 3);
        bottomGrid.Children.Add(toolRow);
        bottomGrid.Children.Add(status);
        bottomGrid.Children.Add(_summary);
        bottomGrid.Children.Add(right);
        Border bottom = new Border { Child = bottomGrid, Name = "BottomRow" };
        bottom.Classes.Add("bottom-row");

        // Key-command row (section 2): optional, full width, directly above the bottom row; hidden while empty.
        ContentControl keyRow = new ContentControl { Name = "KeyRow", IsVisible = false };
        keyRow[!ContentProperty] = this[!KeyRowProperty];
        _keyRow = keyRow;

        // Tool row (section 18): directly under the title row; hidden while empty.
        _toolRow = new ContentControl { Name = "ToolRowHost", IsVisible = false };
        _toolRow[!ContentProperty] = this[!ToolRowProperty];

        DockPanel root = new DockPanel();
        DockPanel.SetDock(title, Dock.Top);
        DockPanel.SetDock(_toolRow, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        DockPanel.SetDock(keyRow, Dock.Bottom);
        root.Children.Add(title);
        root.Children.Add(_toolRow);
        root.Children.Add(bottom);
        root.Children.Add(keyRow);
        root.Children.Add(middle);
        Content = root;

        // Ctrl+B cycles the side panel. The binding goes on the WINDOW (OnAttachedToVisualTree), not on this control:
        // a binding here only fired while the keyboard focus was inside the frame, so with nothing focused Ctrl+B did
        // nothing (found by AppFrameTests). An app that captures keys for a machine screen handles them before they
        // bubble to the window (section 6), so Ctrl+B never steals a guest key.
        _cycleKey = new KeyBinding { Gesture = new KeyGesture(Key.B, KeyModifiers.Control), Command = new CycleCommand(this) };
        ShowSidePanel();
    }

    /// <summary>
    /// Raised when the user dismisses the error strip.
    /// </summary>
    public event EventHandler<RoutedEventArgs>? ErrorDismissed;

    /// <summary>
    /// Occurs when "+ New theme" or "Edit themes..." is clicked in the theme picker. With no handler the frame runs
    /// <see cref="SettingsCommand"/> with the parameter "Appearance", where the theme editor is.
    /// </summary>
    public event ThemeChoices.EditThemes? EditThemesRequested;

    /// <summary>
    /// Gets the theme picker in the bottom row.
    /// </summary>
    public ThemePickerButton ThemePicker { get; private set; } = null!;

    /// <summary>
    /// Gets or sets the app's name in the title row.
    /// </summary>
    public string AppName
    {
        get => GetValue(AppNameProperty);
        set => SetValue(AppNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the app's icon in the title row.
    /// </summary>
    public IImage? AppIcon
    {
        get => GetValue(AppIconProperty);
        set => SetValue(AppIconProperty, value);
    }

    /// <summary>
    /// Gets or sets the app's always-needed controls at the right of the title row.
    /// </summary>
    public object? TitleRight
    {
        get => GetValue(TitleRightProperty);
        set => SetValue(TitleRightProperty, value);
    }

    /// <summary>
    /// Gets or sets what is being worked on, shown instead of the app's icon and name (which the window's title bar
    /// already shows), for example the server and its status; null shows the icon and name.
    /// </summary>
    public object? TitleSubject
    {
        get => GetValue(TitleSubjectProperty);
        set => SetValue(TitleSubjectProperty, value);
    }

    /// <summary>
    /// Gets or sets the app's menu, shown in the title row right after the app's name.
    /// </summary>
    public object? TitleMenu
    {
        get => GetValue(TitleMenuProperty);
        set => SetValue(TitleMenuProperty, value);
    }

    /// <summary>
    /// Gets or sets the optional key-command row directly above the bottom row (UI style guide section 2, for an
    /// app whose main commands are function keys); null hides the row.
    /// </summary>
    public object? KeyRow
    {
        get => GetValue(KeyRowProperty);
        set => SetValue(KeyRowProperty, value);
    }

    /// <summary>
    /// Gets or sets the space around the work area; 24 by default. A window whose work fills the area (two file
    /// panes) uses the window content margin of section 11, 12.
    /// </summary>
    public Thickness WorkMargin
    {
        get => GetValue(WorkMarginProperty);
        set => SetValue(WorkMarginProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether Ctrl+B cycles the side panel; an app whose machines need Ctrl+B
    /// themselves turns it off. The button and the arrows still work.
    /// </summary>
    public bool CycleKeyEnabled
    {
        get => GetValue(CycleKeyEnabledProperty);
        set => SetValue(CycleKeyEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the tool row under the title row (section 18), usually a <see cref="Controls.ToolRow"/> with named
    /// groups; null hides the row.
    /// </summary>
    public object? ToolRow
    {
        get => GetValue(ToolRowProperty);
        set => SetValue(ToolRowProperty, value);
    }

    /// <summary>
    /// Gets or sets the right panel's content (section 18), usually stacked foldable sections such as Details and Chip
    /// info; null hides the panel.
    /// </summary>
    public object? RightPanel
    {
        get => GetValue(RightPanelProperty);
        set => SetValue(RightPanelProperty, value);
    }

    /// <summary>
    /// Gets or sets the right panel's state: open, narrow strip or hidden; bind it two-way to keep it between runs.
    /// </summary>
    public SidePanelState RightPanelState
    {
        get => GetValue(RightPanelStateProperty);
        set => SetValue(RightPanelStateProperty, value);
    }

    /// <summary>
    /// Gets or sets the open right panel's width, never below <see cref="SmallestOpenWidth"/>; an app keeps it between
    /// runs.
    /// </summary>
    public double RightPanelWidth
    {
        get => GetValue(RightPanelWidthProperty);
        set => SetValue(RightPanelWidthProperty, value);
    }

    /// <summary>
    /// Moves the right panel to its next state: open, narrow strip, hidden, then open again.
    /// </summary>
    public void CycleRightPanel()
    {
        RightPanelState = RightPanelState switch
        {
            SidePanelState.Open => SidePanelState.Narrow,
            SidePanelState.Narrow => SidePanelState.Hidden,
            _ => SidePanelState.Open,
        };
    }

    /// <summary>
    /// Gets or sets the side panel's content, usually a stack of <see cref="SideNavItem"/>.
    /// </summary>
    public object? SidePanel
    {
        get => GetValue(SidePanelProperty);
        set => SetValue(SidePanelProperty, value);
    }

    /// <summary>
    /// Gets or sets the side panel's state; bind it two-way to keep it between runs.
    /// </summary>
    public SidePanelState SidePanelState
    {
        get => GetValue(SidePanelStateProperty);
        set => SetValue(SidePanelStateProperty, value);
    }

    /// <summary>
    /// Gets the state the user chose: the same as <see cref="SidePanelState"/>, but open while the panel is a strip only
    /// because the frame is narrow. An app keeps this one between runs.
    /// </summary>
    public SidePanelState ChosenSidePanelState => _autoNarrow ? SidePanelState.Open : SidePanelState;

    /// <summary>
    /// Gets or sets the open side panel's width, never below <see cref="SmallestOpenWidth"/>; an app keeps it between
    /// runs.
    /// </summary>
    public double SidePanelWidth
    {
        get => GetValue(SidePanelWidthProperty);
        set => SetValue(SidePanelWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the bottom-row text that stands in for a hidden side panel ("1 of 4 connected"); null or empty
    /// shows none. Clicking it opens the panel.
    /// </summary>
    public string? SidePanelSummary
    {
        get => GetValue(SidePanelSummaryProperty);
        set => SetValue(SidePanelSummaryProperty, value);
    }

    /// <summary>
    /// Gets or sets the work area's content.
    /// </summary>
    public object? Work
    {
        get => GetValue(WorkProperty);
        set => SetValue(WorkProperty, value);
    }

    /// <summary>
    /// Gets or sets the error in the red strip; null or empty hides the strip.
    /// </summary>
    public string? ErrorMessage
    {
        get => GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    /// <summary>
    /// Gets or sets the command the strip's Dismiss button runs (as well as raising <see cref="ErrorDismissed"/>).
    /// </summary>
    public ICommand? DismissErrorCommand
    {
        get => GetValue(DismissErrorCommandProperty);
        set => SetValue(DismissErrorCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the command of the Settings gear, the first bottom-row icon; null hides the gear.
    /// </summary>
    public ICommand? SettingsCommand
    {
        get => GetValue(SettingsCommandProperty);
        set => SetValue(SettingsCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the app's own tool icons, after Settings and the theme picker.
    /// </summary>
    public object? BottomTools
    {
        get => GetValue(BottomToolsProperty);
        set => SetValue(BottomToolsProperty, value);
    }

    /// <summary>
    /// Gets or sets the one status text in the middle of the bottom row (normal status only, never errors).
    /// </summary>
    public string? StatusText
    {
        get => GetValue(StatusTextProperty);
        set => SetValue(StatusTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the right end of the bottom row: live status lights, MCP and version.
    /// </summary>
    public object? BottomRight
    {
        get => GetValue(BottomRightProperty);
        set => SetValue(BottomRightProperty, value);
    }

    /// <summary>
    /// Gets or sets the key of the page showing; the <see cref="SideNavItem"/> with that <see cref="SideNavItem.Key"/>
    /// is marked as selected, every other entry is not.
    /// </summary>
    public string? SelectedNavKey
    {
        get => GetValue(SelectedNavKeyProperty);
        set => SetValue(SelectedNavKeyProperty, value);
    }

    /// <summary>
    /// Moves the side panel to its next state: open, narrow strip, hidden, then open again.
    /// </summary>
    public void CycleSidePanel()
    {
        SidePanelState = SidePanelState switch
        {
            SidePanelState.Open => SidePanelState.Narrow,
            SidePanelState.Narrow => SidePanelState.Hidden,
            _ => SidePanelState.Open,
        };
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _keyOwner = TopLevel.GetTopLevel(this);
        ShowCycleKey();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _keyOwner?.KeyBindings.Remove(_cycleKey);
        _keyOwner = null;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SidePanelStateProperty)
        {
            // A state somebody chose stays, also when the frame is widened again.
            if (!_changingState)
                _autoNarrow = false;
            ShowSidePanel();
        }
        else if (change.Property == SidePanelWidthProperty || change.Property == SidePanelSummaryProperty)
        {
            ShowSidePanel();
        }
        else if (change.Property == BoundsProperty)
        {
            OnWidthChanged(change.GetOldValue<Rect>().Width, change.GetNewValue<Rect>().Width);
        }
        else if (change.Property == RightPanelProperty || change.Property == RightPanelStateProperty || change.Property == RightPanelWidthProperty)
        {
            ShowRightPanel();
        }
        else if (change.Property == ToolRowProperty)
        {
            _toolRow.IsVisible = change.NewValue != null;
        }
        else if (change.Property == KeyRowProperty)
        {
            _keyRow.IsVisible = change.NewValue != null;
        }
        else if (change.Property == ErrorMessageProperty)
        {
            _errorText.Text = ErrorMessage;
            _errorStrip.IsVisible = !string.IsNullOrEmpty(ErrorMessage);
        }
        else if (change.Property == SelectedNavKeyProperty || change.Property == SidePanelProperty)
        {
            ShowSelected();
            if (change.Property == SidePanelProperty)
                ShowSidePanel();
        }
        else if (change.Property == AppIconProperty || change.Property == TitleSubjectProperty)
        {
            _icon.IsVisible = AppIcon != null && TitleSubject == null;
            _name.IsVisible = TitleSubject == null;
            _subject.IsVisible = TitleSubject != null;
        }
        else if (change.Property == CycleKeyEnabledProperty)
        {
            ShowCycleKey();
        }
        else if (change.Property == SettingsCommandProperty)
        {
            _settings.IsVisible = SettingsCommand != null;
        }
    }

    /// <summary>
    /// Told by a side menu that it was put on screen, perhaps inside the app's own control, so it learns the state.
    /// </summary>
    internal void MenuAttached()
    {
        ShowSidePanel();

        // Its rows are new to the frame, so the selected one is marked again.
        ShowSelected();
    }

    // The first side menu in the side panel: the panel itself, or inside panels, content controls and decorators.
    private static SideMenu? FindMenu(Control control)
    {
        if (control is SideMenu menu)
            return menu;
        if (control is Panel panel)
        {
            for (int i = 0; i < panel.Children.Count; i++)
            {
                SideMenu? found = FindMenu(panel.Children[i]);
                if (found != null)
                    return found;
            }
        }
        else if (control is ContentControl cc && cc.Content is Control inner)
        {
            return FindMenu(inner);
        }
        else if (control is Decorator d && d.Child != null)
        {
            return FindMenu(d.Child);
        }

        return null;
    }

    /// <summary>
    /// Marks the entry of the page showing again, after the side panel's rows were changed.
    /// </summary>
    internal void ShowSelected()
    {
        if (SidePanel is Control panel)
            MarkSelected(panel);
    }

    // Marks the entry whose key is the page showing, walking the side panel's own controls (entries may sit in
    // nested panels, for example under group headings). Entries without a key are left as the app set them.
    private void MarkSelected(Control control)
    {
        if (control is SideNavItem item)
        {
            if (item.Key.Length != 0)
                item.IsSelected = item.Key == SelectedNavKey;
            return;
        }

        // Its rows themselves: just after a change the control that shows them still has the old ones.
        if (control is SideMenu menu)
        {
            if (menu.Rows != null)
                MarkSelected(menu.Rows);
            return;
        }

        if (control is Panel panel)
        {
            for (int i = 0; i < panel.Children.Count; i++)
                MarkSelected(panel.Children[i]);
        }
        else if (control is ContentControl cc && cc.Content is Control inner)
        {
            MarkSelected(inner);
        }
        else if (control is Decorator d && d.Child != null)
        {
            MarkSelected(d.Child);
        }
    }

    private void ShowCycleKey()
    {
        if (_keyOwner == null)
            return;
        if (!CycleKeyEnabled)
            _keyOwner.KeyBindings.Remove(_cycleKey);
        else if (!_keyOwner.KeyBindings.Contains(_cycleKey))
            _keyOwner.KeyBindings.Add(_cycleKey);
    }

    private static Button PanelArrow(string icon, string name, string tip, HorizontalAlignment side)
    {
        Button button = new Button { Content = LineIcons.Make(icon), Name = name, HorizontalAlignment = side, Margin = new Thickness(0, 0, 0, 4) };
        button.Classes.Add("icon");
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
        return button;
    }

    private void ShowSidePanel()
    {
        SidePanelState state = SidePanelState;
        _side.IsVisible = state != SidePanelState.Hidden;
        _side.Width = state == SidePanelState.Narrow ? NarrowWidth : SidePanelWidth;
        _side.Classes.Set("narrow", state == SidePanelState.Narrow);
        _shrink.IsVisible = state == SidePanelState.Open;
        _widen.IsVisible = state == SidePanelState.Narrow;

        // A side menu scrolls its own rows, so its filter box and description stay in place. It may sit inside the app's
        // own control (RetroCommander keeps its menus and events in one), so it is looked for, not only taken as is.
        SideMenu? menu = SidePanel is Control panel ? FindMenu(panel) : null;
        _sideScroll.VerticalScrollBarVisibility = menu != null ? global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled : global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto;
        menu?.SetNarrow(state == SidePanelState.Narrow);

        // The edge stays while it is dragged, so a drag that snapped to the strip can be taken back.
        _edge.IsVisible = state == SidePanelState.Open || _dragging;
        _summary.Content = SidePanelSummary;
        _summary.IsVisible = state == SidePanelState.Hidden && !string.IsNullOrEmpty(SidePanelSummary);
    }

    private void ShowRightPanel()
    {
        SidePanelState state = RightPanelState;
        bool shown = RightPanel != null && state != SidePanelState.Hidden;
        _right.IsVisible = shown;
        _right.Width = state == SidePanelState.Narrow ? NarrowWidth : RightPanelWidth;
        _right.Classes.Set("narrow", state == SidePanelState.Narrow);
        _rightShrink.IsVisible = state == SidePanelState.Open;
        _rightWiden.IsVisible = state == SidePanelState.Narrow;
        if (_right.Child is DockPanel parts && parts.Children.Count > 2)
            parts.Children[2].IsVisible = state == SidePanelState.Open;
        _rightEdge.IsVisible = RightPanel != null && (state == SidePanelState.Open || _rightDragging);
    }

    private void OnRightEdgePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_rightEdge).Properties.IsLeftButtonPressed)
            return;
        e.Handled = true;
        if (e.ClickCount == 2)
        {
            EndRightDrag();
            RightPanelWidth = RightOpenWidth;
            return;
        }

        _rightDragging = true;
        e.Pointer.Capture(_rightEdge);
    }

    private void OnRightEdgeMoved(object? sender, PointerEventArgs e)
    {
        if (!_rightDragging)
            return;
        double width = Bounds.Width - e.GetPosition(this).X;
        if (width < SmallestOpenWidth)
        {
            RightPanelState = SidePanelState.Narrow;
            return;
        }

        // Some of the work area stays in view.
        RightPanelWidth = Math.Min(width, Bounds.Width - SmallestOpenWidth);
        RightPanelState = SidePanelState.Open;
    }

    private void EndRightDrag()
    {
        if (!_rightDragging)
            return;
        _rightDragging = false;
        ShowRightPanel();
    }

    // Only going past the limit counts, so a panel opened by hand in a narrow frame stays open.
    private void OnWidthChanged(double before, double now)
    {
        if (now <= 0)
            return;
        if (now < AutoNarrowBelow && (before >= AutoNarrowBelow || before <= 0))
        {
            if (SidePanelState != SidePanelState.Open)
                return;
            _autoNarrow = true;
            ChangeState(SidePanelState.Narrow);
        }
        else if (now >= AutoNarrowBelow && _autoNarrow)
        {
            ChangeState(SidePanelState.Open);
            _autoNarrow = false;
        }
    }

    private void ChangeState(SidePanelState state)
    {
        _changingState = true;
        try
        {
            SidePanelState = state;
        }
        finally
        {
            _changingState = false;
        }
    }

    private void OnEdgePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_edge).Properties.IsLeftButtonPressed)
            return;
        e.Handled = true;
        if (e.ClickCount == 2)
        {
            EndDrag();
            SidePanelWidth = OpenWidth;
            return;
        }

        _dragging = true;
        e.Pointer.Capture(_edge);
    }

    private void OnEdgeMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging)
            return;
        double width = e.GetPosition(this).X;
        if (width < SmallestOpenWidth)
        {
            SidePanelState = SidePanelState.Narrow;
            return;
        }

        // Some of the work area stays in view.
        SidePanelWidth = Math.Min(width, Bounds.Width - SmallestOpenWidth);
        SidePanelState = SidePanelState.Open;
    }

    private void OnEdgeReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
        EndDrag();
    }

    private void EndDrag()
    {
        if (!_dragging)
            return;
        _dragging = false;
        ShowSidePanel();
    }

    private void OnDismissClick(object? sender, RoutedEventArgs e)
    {
        if (DismissErrorCommand != null && DismissErrorCommand.CanExecute(null))
            DismissErrorCommand.Execute(null);
        ErrorDismissed?.Invoke(this, e);
    }

    // Ctrl+B's command: cycles the side panel of one frame.
    private sealed class CycleCommand : ICommand
    {
        private readonly AppFrame _frame;

        public CycleCommand(AppFrame frame)
        {
            _frame = frame;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _frame.CycleSidePanel();
    }
}

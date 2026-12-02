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
///    cycle the three. <see cref="SideNavItem"/> entries switch between full name and badge by themselves.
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

    private readonly Border _side;
    private readonly Border _errorStrip;
    private readonly SelectableTextBlock _errorText;
    private readonly Button _settings;
    private readonly Image _icon;
    private readonly ContentControl _keyRow;
    private readonly KeyBinding _cycleKey;
    private TopLevel? _keyOwner;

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
        // The app's menu, right after its name (section 1: "the menu" follows the app name).
        ContentControl titleMenu = new ContentControl { Name = "TitleMenu", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        titleMenu[!ContentProperty] = this[!TitleMenuProperty];
        StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        left.Children.Add(panelButton);
        left.Children.Add(icon);
        left.Children.Add(name);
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
        ScrollViewer sideScroll = new ScrollViewer { Content = sideContent, HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        _side = new Border { Child = sideScroll, Name = "SidePanelHost", Width = OpenWidth };
        _side.Classes.Add("side-panel");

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

        Grid middle = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(workArea, 1);
        middle.Children.Add(_side);
        middle.Children.Add(workArea);

        // ---- Bottom row ----
        _settings = new Button { Content = LineIcons.Make(LineIcons.Gear), Name = "SettingsButton", IsVisible = false };
        _settings.Classes.Add("icon");
        ToolTip.SetTip(_settings, "Settings");
        AutomationProperties.SetName(_settings, "Settings");
        _settings[!Button.CommandProperty] = this[!SettingsCommandProperty];
        ThemePickerButton picker = new ThemePickerButton { Name = "ThemePicker", VerticalAlignment = VerticalAlignment.Center };
        ContentControl tools = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        tools[!ContentProperty] = this[!BottomToolsProperty];
        StackPanel toolRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        toolRow.Children.Add(_settings);
        toolRow.Children.Add(picker);
        toolRow.Children.Add(tools);

        TextBlock status = new TextBlock { Name = "StatusText", Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        status[!TextBlock.TextProperty] = this[!StatusTextProperty];
        ContentControl right = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        right[!ContentProperty] = this[!BottomRightProperty];
        Grid bottomGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(status, 1);
        Grid.SetColumn(right, 2);
        bottomGrid.Children.Add(toolRow);
        bottomGrid.Children.Add(status);
        bottomGrid.Children.Add(right);
        Border bottom = new Border { Child = bottomGrid, Name = "BottomRow" };
        bottom.Classes.Add("bottom-row");

        // Key-command row (section 2): optional, full width, directly above the bottom row; hidden while empty.
        ContentControl keyRow = new ContentControl { Name = "KeyRow", IsVisible = false };
        keyRow[!ContentProperty] = this[!KeyRowProperty];
        _keyRow = keyRow;

        DockPanel root = new DockPanel();
        DockPanel.SetDock(title, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        DockPanel.SetDock(keyRow, Dock.Bottom);
        root.Children.Add(title);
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
        if (_keyOwner != null && !_keyOwner.KeyBindings.Contains(_cycleKey))
            _keyOwner.KeyBindings.Add(_cycleKey);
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
            ShowSidePanel();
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
            if (SidePanel is Control panel)
                MarkSelected(panel);
        }
        else if (change.Property == AppIconProperty)
        {
            _icon.IsVisible = AppIcon != null;
        }
        else if (change.Property == SettingsCommandProperty)
        {
            _settings.IsVisible = SettingsCommand != null;
        }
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

    private void ShowSidePanel()
    {
        SidePanelState state = SidePanelState;
        _side.IsVisible = state != SidePanelState.Hidden;
        _side.Width = state == SidePanelState.Narrow ? NarrowWidth : OpenWidth;
        _side.Classes.Set("narrow", state == SidePanelState.Narrow);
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

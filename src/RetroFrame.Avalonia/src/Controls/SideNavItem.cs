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
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One entry in the side panel: icon, name and status dot while the panel is open; the icon with the dot in its corner
/// while it is a narrow strip.
/// </summary>
/// <remarks>
/// UI style guide section 2: the narrow strip shows the item's own icon and hover shows the full name. An entry
/// with neither <see cref="Kind"/> nor <see cref="Icon"/> still shows a short badge (D1, 5K, OP) in the strip.
/// The selected entry has the theme's selected fill and an accent line on its left. Put entries in
/// <see cref="AppFrame.SidePanel"/>; the frame switches them between full name and badge.
/// </remarks>
public sealed class SideNavItem : Button
{
    /// <summary>
    /// Defines the <see cref="Text"/> property.
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(Text), string.Empty);

    /// <summary>
    /// Defines the <see cref="Badge"/> property.
    /// </summary>
    public static readonly StyledProperty<string> BadgeProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(Badge), string.Empty);

    /// <summary>
    /// Defines the <see cref="IsSelected"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<SideNavItem, bool>(nameof(IsSelected));

    /// <summary>
    /// Defines the <see cref="Key"/> property.
    /// </summary>
    public static readonly StyledProperty<string> KeyProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(Key), string.Empty);

    /// <summary>
    /// Defines the <see cref="Kind"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemKind> KindProperty =
        AvaloniaProperty.Register<SideNavItem, ItemKind>(nameof(Kind));

    /// <summary>
    /// Defines the <see cref="Colour"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemColour> ColourProperty =
        AvaloniaProperty.Register<SideNavItem, ItemColour>(nameof(Colour));

    /// <summary>
    /// Defines the <see cref="Icon"/> property.
    /// </summary>
    public static readonly StyledProperty<string> IconProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(Icon), string.Empty);

    /// <summary>
    /// Defines the <see cref="Status"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemStatus> StatusProperty =
        AvaloniaProperty.Register<SideNavItem, ItemStatus>(nameof(Status));

    /// <summary>
    /// Defines the <see cref="StatusText"/> property.
    /// </summary>
    public static readonly StyledProperty<string> StatusTextProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(StatusText), string.Empty);

    /// <summary>
    /// Defines the <see cref="Indent"/> property.
    /// </summary>
    public static readonly StyledProperty<int> IndentProperty =
        AvaloniaProperty.Register<SideNavItem, int>(nameof(Indent));

    /// <summary>
    /// The width of one step of <see cref="Indent"/>.
    /// </summary>
    public const double IndentStep = 16;

    /// <summary>
    /// Defines the <see cref="Note"/> property.
    /// </summary>
    public static readonly StyledProperty<string> NoteProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(Note), string.Empty);

    /// <summary>
    /// Defines the <see cref="StartCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> StartCommandProperty =
        AvaloniaProperty.Register<SideNavItem, ICommand?>(nameof(StartCommand));

    /// <summary>
    /// Defines the <see cref="StartAnotherCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> StartAnotherCommandProperty =
        AvaloniaProperty.Register<SideNavItem, ICommand?>(nameof(StartAnotherCommand));

    /// <summary>
    /// Defines the <see cref="StartAnotherParameter"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> StartAnotherParameterProperty =
        AvaloniaProperty.Register<SideNavItem, object?>(nameof(StartAnotherParameter));

    /// <summary>
    /// Defines the <see cref="StartAnotherText"/> property.
    /// </summary>
    public static readonly StyledProperty<string> StartAnotherTextProperty =
        AvaloniaProperty.Register<SideNavItem, string>(nameof(StartAnotherText), "Start another");

    /// <summary>
    /// Defines the <see cref="EditSettingsCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> EditSettingsCommandProperty =
        AvaloniaProperty.Register<SideNavItem, ICommand?>(nameof(EditSettingsCommand));

    private readonly Border _indent;
    private MenuItem? _startAnother;
    private MenuItem? _editSettings;
    private bool _ownMenu;
    private bool _placing;
    private readonly TextBlock _note;
    private readonly ItemTile _tile;
    private readonly Ellipse _dot;
    private readonly TextBlock _full;
    private readonly TextBlock _badge;

    /// <summary>
    /// Initializes a new instance of the <see cref="SideNavItem"/> class.
    /// </summary>
    public SideNavItem()
    {
        _full = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis };
        _full.Classes.Add("nav-full");
        _badge = new TextBlock { FontSize = 11, FontWeight = global::Avalonia.Media.FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _badge.Classes.Add("nav-badge");
        _tile = new ItemTile { IsVisible = false };
        _tile[!ItemTile.KindProperty] = this[!KindProperty];
        _tile[!ItemTile.IconProperty] = this[!IconProperty];
        _tile[!ItemTile.ColourProperty] = this[!ColourProperty];
        _tile[!ItemTile.StatusProperty] = this[!StatusProperty];
        _dot = new Ellipse { Margin = new Thickness(8, 0, 0, 0) };
        _dot.Classes.Add("status-dot");
        _dot.Classes.Add("nav-dot");
        Grid row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto,Auto") };
        row.Classes.Add("nav-row");
        // Empty space before the icon; the strip's style hides it.
        _indent = new Border();
        _indent.Classes.Add("nav-indent");
        Grid.SetColumn(_tile, 1);
        Grid.SetColumn(_full, 2);
        _note = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        _note.Classes.Add("nav-note");
        _note.Classes.Add("secondary");
        Grid.SetColumn(_note, 3);
        Grid.SetColumn(_dot, 4);
        row.Children.Add(_note);
        row.Children.Add(_indent);
        row.Children.Add(_tile);
        row.Children.Add(_full);
        row.Children.Add(_dot);
        Panel content = new Panel();
        content.Children.Add(row);
        content.Children.Add(_badge);
        Content = content;
        Classes.Add("nav-item");
        HorizontalAlignment = HorizontalAlignment.Stretch;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Gets or sets the full name shown while the panel is open.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets the short badge shown while the panel is a narrow strip (two or three letters); empty uses the
    /// first two letters of <see cref="Text"/>.
    /// </summary>
    public string Badge
    {
        get => GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    /// <summary>
    /// Gets or sets the name of the page this entry opens; the frame marks the entry whose key is
    /// <see cref="AppFrame.SelectedNavKey"/>.
    /// </summary>
    public string Key
    {
        get => GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this entry is the one showing in the work area.
    /// </summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Gets or sets how many steps the entry is moved right under its group while the panel is open.
    /// </summary>
    public int Indent
    {
        get => GetValue(IndentProperty);
        set => SetValue(IndentProperty, value);
    }

    /// <summary>
    /// Gets or sets a short text at the right end of the row ("NDFS", "SFTP"); empty shows none. Not in the strip.
    /// </summary>
    public string Note
    {
        get => GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    /// <summary>
    /// Gets or sets what a double click or Enter does: start the thing, or bring it to the front when it is already
    /// started (UI style guide section 3). Its parameter is <see cref="Button.CommandParameter"/>. Starting another one
    /// is <see cref="StartAnotherCommand"/>, in the row's <see cref="Control.ContextMenu"/>, which also opens with the
    /// menu key and Shift+F10.
    /// </summary>
    public ICommand? StartCommand
    {
        get => GetValue(StartCommandProperty);
        set => SetValue(StartCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets what the row menu's entry "Start another" does; null, the default, shows no such entry. Set it only
    /// where the app allows several of the thing at once (UI style guide section 3: today RetroTerm's connections). The
    /// entry goes first in the row's <see cref="Control.ContextMenu"/>, which is made when the app has none; its
    /// parameter is <see cref="Button.CommandParameter"/>. An app's own menu must hold its entries in Items, not
    /// fill them from ItemsSource, or the entry cannot be put in.
    /// </summary>
    public ICommand? StartAnotherCommand
    {
        get => GetValue(StartAnotherCommandProperty);
        set => SetValue(StartAnotherCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the parameter of <see cref="StartAnotherCommand"/>; null, the default, gives it the row's own
    /// <see cref="Button.CommandParameter"/>. An app whose rows run named commands sets it: the row opens the tool
    /// ("ui.tool.open pad") and this entry opens one more ("ui.tool.another pad").
    /// </summary>
    public object? StartAnotherParameter
    {
        get => GetValue(StartAnotherParameterProperty);
        set => SetValue(StartAnotherParameterProperty, value);
    }

    /// <summary>
    /// Gets or sets the words of the <see cref="StartAnotherCommand"/> entry, named per app (RetroTerm: "Connect").
    /// </summary>
    public string StartAnotherText
    {
        get => GetValue(StartAnotherTextProperty);
        set => SetValue(StartAnotherTextProperty, value);
    }

    /// <summary>
    /// Gets or sets what the row menu's entry "Edit settings..." does; null, the default, shows no such entry. Set it
    /// where the thing has settings. It comes after the start entry; its parameter is
    /// <see cref="Button.CommandParameter"/>.
    /// </summary>
    public ICommand? EditSettingsCommand
    {
        get => GetValue(EditSettingsCommandProperty);
        set => SetValue(EditSettingsCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the colour of the icon when it has no <see cref="Kind"/>, for a row that is not a thing but a choice.
    /// </summary>
    public ItemColour Colour
    {
        get => GetValue(ColourProperty);
        set => SetValue(ColourProperty, value);
    }

    /// <summary>
    /// Gets or sets the kind of thing this entry is, which gives its colour and icon.
    /// </summary>
    public ItemKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>
    /// Gets or sets an icon (path data from <see cref="LineIcons"/>) to use instead of the kind's own.
    /// </summary>
    public string Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets the state of the entry's status dot.
    /// </summary>
    public ItemStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets the state in words for the tooltip and screen readers; empty uses a plain word for
    /// <see cref="Status"/>, so colour is never the only signal.
    /// </summary>
    public string StatusText
    {
        get => GetValue(StatusTextProperty);
        set => SetValue(StatusTextProperty, value);
    }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(Button);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Enter starts, where there is something to start; otherwise it is a click, as on any button.
        if (e.Key == global::Avalonia.Input.Key.Enter && e.KeyModifiers == KeyModifiers.None && Start())
        {
            e.Handled = true;
            return;
        }

        // The menu key and Shift+F10 open the row's menu (section 3): Avalonia did not open it from the keyboard in
        // the headless tests, so the row does it itself.
        bool menuKey = e.Key == global::Avalonia.Input.Key.Apps || (e.Key == global::Avalonia.Input.Key.F10 && e.KeyModifiers == KeyModifiers.Shift);
        if (menuKey && ContextMenu != null)
        {
            ContextMenu.Open(this);
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.ClickCount == 2 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && Start())
            e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty || change.Property == BadgeProperty)
        {
            _full.Text = Text;
            string badge = Badge.Length != 0 ? Badge : (Text.Length > 2 ? Text.Substring(0, 2) : Text);
            _badge.Text = badge.ToUpperInvariant();
            ShowTip();
        }
        else if (change.Property == KindProperty || change.Property == IconProperty)
        {
            bool hasIcon = Kind != ItemKind.None || Icon.Length != 0;
            _tile.IsVisible = hasIcon;
            _full.Margin = new Thickness(hasIcon ? 8 : 0, 0, 0, 0);
            Classes.Set("has-icon", hasIcon);
        }
        else if (change.Property == StatusProperty || change.Property == StatusTextProperty)
        {
            ItemTile.SetDot(_dot, Status);
            Classes.Set("has-status", Status != ItemStatus.None);
            ShowTip();
        }
        else if (change.Property == NoteProperty)
        {
            _note.Text = Note;
            // A class, not IsVisible: a value set here would win over the strip's style that hides it.
            _note.Classes.Set("shown", Note.Length != 0);
        }
        else if (change.Property == IndentProperty)
        {
            _indent.Width = Math.Max(0, Indent) * IndentStep;
        }
        else if (change.Property == IsSelectedProperty)
        {
            Classes.Set("chosen", IsSelected);
        }
        else if (change.Property == StartAnotherCommandProperty || change.Property == StartAnotherTextProperty || change.Property == StartAnotherParameterProperty
            || change.Property == EditSettingsCommandProperty || change.Property == CommandParameterProperty)
        {
            PlaceEntries();
        }
        else if (change.Property == ContextMenuProperty && !_placing)
        {
            // The app gave the row its own menu: the entry moves into it.
            _ownMenu = false;
            _startAnother = null;
            _editSettings = null;
            PlaceEntries();
        }
    }

    // Puts the row's own entries first in its menu, the start entry then "Edit settings...", while there is a command
    // for each, and takes them out when there is not; a menu made only for them goes too.
    private void PlaceEntries()
    {
        _placing = true;
        try
        {
            bool any = StartAnotherCommand != null || EditSettingsCommand != null;
            if (any && ContextMenu == null)
            {
                ContextMenu = new ContextMenu();
                _ownMenu = true;
            }

            ContextMenu? menu = ContextMenu;
            _startAnother = Place(menu, _startAnother, StartAnotherCommand, "StartAnother", StartAnotherText, 0);
            if (_startAnother != null && StartAnotherParameter != null)
                _startAnother.CommandParameter = StartAnotherParameter;
            _editSettings = Place(menu, _editSettings, EditSettingsCommand, "EditSettings", "Edit settings...", _startAnother != null ? 1 : 0);
            if (!any && _ownMenu)
            {
                ContextMenu = null;
                _ownMenu = false;
            }
        }
        finally
        {
            _placing = false;
        }
    }

    // One entry: made and put at its place when there is a command, taken out when there is none.
    private MenuItem? Place(ContextMenu? menu, MenuItem? item, ICommand? command, string name, string header, int index)
    {
        if (command == null)
        {
            if (item != null && menu != null)
                menu.Items.Remove(item);
            return null;
        }

        if (item == null)
        {
            item = new MenuItem { Name = name };
            menu!.Items.Insert(index, item);
        }

        item.Header = header;
        item.Command = command;
        item.CommandParameter = CommandParameter;
        return item;
    }

    private bool Start()
    {
        ICommand? start = StartCommand;
        if (start == null || !start.CanExecute(CommandParameter))
            return false;
        start.Execute(CommandParameter);
        return true;
    }

    private void ShowTip()
    {
        string state = StatusText.Length != 0 ? StatusText : Status switch
        {
            ItemStatus.Off => "off",
            ItemStatus.On => "on",
            ItemStatus.Warning => "warning",
            ItemStatus.Fault => "fault",
            _ => string.Empty,
        };
        string tip = state.Length != 0 ? Text + " - " + state : Text;
        ToolTip.SetTip(this, tip);
        AutomationProperties.SetName(this, tip);
    }
}

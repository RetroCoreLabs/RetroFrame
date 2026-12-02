//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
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

    private readonly Border _indent;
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
        _tile[!ItemTile.StatusProperty] = this[!StatusProperty];
        _dot = new Ellipse { Margin = new Thickness(8, 0, 0, 0) };
        _dot.Classes.Add("status-dot");
        _dot.Classes.Add("nav-dot");
        Grid row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto") };
        row.Classes.Add("nav-row");
        // Empty space before the icon; the strip's style hides it.
        _indent = new Border();
        _indent.Classes.Add("nav-indent");
        Grid.SetColumn(_tile, 1);
        Grid.SetColumn(_full, 2);
        Grid.SetColumn(_dot, 3);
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
        else if (change.Property == IndentProperty)
        {
            _indent.Width = Math.Max(0, Indent) * IndentStep;
        }
        else if (change.Property == IsSelectedProperty)
        {
            Classes.Set("chosen", IsSelected);
        }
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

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
using Avalonia.Layout;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One entry in the side panel: its full name while the panel is open, a short badge while it is a narrow strip.
/// </summary>
/// <remarks>
/// UI style guide section 2: the narrow strip shows a short badge per item (D1, 5K, OP) and hover shows the full name.
/// The selected entry has the theme's selected fill and its name in the accent colour. Put entries in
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
        Panel content = new Panel();
        content.Children.Add(_full);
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
            ToolTip.SetTip(this, Text);
            AutomationProperties.SetName(this, Text);
        }
        else if (change.Property == IsSelectedProperty)
        {
            Classes.Set("chosen", IsSelected);
        }
    }
}

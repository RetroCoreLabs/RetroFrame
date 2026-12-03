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
using Avalonia.Controls.Primitives;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// An icon-only button that stays pressed while something is on, such as the virtual keyboard.
/// </summary>
/// <remarks>
/// The same 24 square and hover as <see cref="PopOutButton"/>; while <see cref="ToggleButton.IsChecked"/> it has the
/// selected fill and draws its icon in the accent colour. The app sets <see cref="Icon"/>, <see cref="Tip"/> and binds
/// IsChecked to the state (or gives a Command that changes it).
/// </remarks>
public sealed class IconToggleButton : ToggleButton
{
    /// <summary>
    /// Defines the <see cref="Icon"/> property.
    /// </summary>
    public static readonly StyledProperty<string> IconProperty =
        AvaloniaProperty.Register<IconToggleButton, string>(nameof(Icon), string.Empty);

    /// <summary>
    /// Defines the <see cref="Tip"/> property.
    /// </summary>
    public static readonly StyledProperty<string> TipProperty =
        AvaloniaProperty.Register<IconToggleButton, string>(nameof(Tip), string.Empty);

    /// <summary>
    /// Initializes a new instance of the <see cref="IconToggleButton"/> class.
    /// </summary>
    public IconToggleButton()
    {
        Classes.Add("icon-button");
    }

    /// <summary>
    /// Gets or sets the icon, path data from <see cref="LineIcons"/>.
    /// </summary>
    public string Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets the tooltip, which is also what a screen reader says.
    /// </summary>
    public string Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(ToggleButton);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconProperty)
        {
            Content = Icon.Length != 0 ? LineIcons.Make(Icon) : null;
        }
        else if (change.Property == TipProperty)
        {
            ToolTip.SetTip(this, Tip.Length != 0 ? Tip : null);
            AutomationProperties.SetName(this, Tip);
        }
    }
}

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

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The button that moves a tab or a tool to its own window and back: an icon, no text (UI style guide section 5).
/// </summary>
/// <remarks>
/// A line icon 16 in a 24 square, transparent until hovered. Inside the main window it shows an arrow leaving a box,
/// "Open in own window"; in its own window an arrow going into a box, "Back to main window". The app sets
/// <see cref="IsInOwnWindow"/> and gives the <see cref="Button.Command"/> (its named ui command).
/// </remarks>
public sealed class PopOutButton : Button
{
    /// <summary>
    /// The tooltip while inside the main window.
    /// </summary>
    public const string OpenTip = "Open in own window";

    /// <summary>
    /// The tooltip while in its own window.
    /// </summary>
    public const string BackTip = "Back to main window";

    /// <summary>
    /// Defines the <see cref="IsInOwnWindow"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsInOwnWindowProperty =
        AvaloniaProperty.Register<PopOutButton, bool>(nameof(IsInOwnWindow));

    /// <summary>
    /// Initializes a new instance of the <see cref="PopOutButton"/> class.
    /// </summary>
    public PopOutButton()
    {
        Classes.Add("icon-button");
        Show();
    }

    /// <summary>
    /// Gets or sets a value indicating whether the thing is in its own window now, which turns the button into "back".
    /// </summary>
    public bool IsInOwnWindow
    {
        get => GetValue(IsInOwnWindowProperty);
        set => SetValue(IsInOwnWindowProperty, value);
    }

    /// <summary>
    /// Gets the icon shown now: <see cref="LineIcons.PopOut"/> or <see cref="LineIcons.PutBack"/>.
    /// </summary>
    public string IconData => IsInOwnWindow ? LineIcons.PutBack : LineIcons.PopOut;

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(Button);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsInOwnWindowProperty)
            Show();
    }

    private void Show()
    {
        Content = LineIcons.Make(IconData);
        string tip = IsInOwnWindow ? BackTip : OpenTip;
        ToolTip.SetTip(this, tip);
        AutomationProperties.SetName(this, tip);
    }
}

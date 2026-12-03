//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia;
using Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The setting "Coloured icons" for an app's Settings, Appearance. It applies at once and saves itself, like the theme.
/// </summary>
public sealed class ColouredIconsCheckBox : CheckBox
{
    // True while the box only shows a change made elsewhere.
    private bool _showing;

    /// <summary>
    /// Initializes a new instance of the <see cref="ColouredIconsCheckBox"/> class.
    /// </summary>
    public ColouredIconsCheckBox()
    {
        Content = "Coloured icons";
        ToolTip.SetTip(this, "Draw each item's icon in its own colour. Off draws the same icons in the text colour.");
        ShowSetting();
    }

    /// <summary>
    /// What a click on the box does.
    /// </summary>
    /// <param name="coloured">
    /// True to draw the icons in colour.
    /// </param>
    public delegate void ColouredIconsPicked(bool coloured);

    /// <summary>
    /// Gets or sets what a click does, for an app that runs its own named command (UI style guide section 13); null
    /// changes and saves the setting directly. The box then shows the setting as it really is.
    /// </summary>
    public ColouredIconsPicked? PickColouredIcons { get; set; }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(CheckBox);

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied += OnApplied;
        ShowSetting();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.Applied -= OnApplied;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsCheckedProperty || _showing)
            return;
        if (PickColouredIcons == null)
        {
            ThemeManager.Instance.SetColouredIcons(IsChecked == true);
            return;
        }

        PickColouredIcons(IsChecked == true);
        ShowSetting();
    }

    private void OnApplied(string themeId)
    {
        ShowSetting();
    }

    private void ShowSetting()
    {
        _showing = true;
        IsChecked = ThemeManager.Instance.ColouredIcons;
        _showing = false;
    }
}

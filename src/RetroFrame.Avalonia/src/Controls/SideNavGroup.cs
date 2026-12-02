//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The start of a group in the side panel: a small caption while the panel is open, a thin line while it is a strip.
/// </summary>
/// <remarks>
/// With no <see cref="Text"/> it is a thin line in both states. The <see cref="Picture"/> stands before the caption
/// while the setting "Coloured icons" is on (UI style guide section 9, pictures on section names).
/// </remarks>
public sealed class SideNavGroup : Panel
{
    /// <summary>
    /// Defines the <see cref="Text"/> property.
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<SideNavGroup, string>(nameof(Text), string.Empty);

    /// <summary>
    /// Defines the <see cref="Picture"/> property.
    /// </summary>
    public static readonly StyledProperty<string> PictureProperty =
        AvaloniaProperty.Register<SideNavGroup, string>(nameof(Picture), string.Empty);

    /// <summary>
    /// Defines the <see cref="IsSubgroup"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsSubgroupProperty =
        AvaloniaProperty.Register<SideNavGroup, bool>(nameof(IsSubgroup));

    private readonly TextBlock _caption;
    private readonly Border _line;

    /// <summary>
    /// Initializes a new instance of the <see cref="SideNavGroup"/> class.
    /// </summary>
    public SideNavGroup()
    {
        _caption = new TextBlock();
        _caption.Classes.Add("nav-group");
        _line = new Border();
        _line.Classes.Add("nav-line");
        _line.Classes.Add("always");
        Children.Add(_line);
    }

    /// <summary>
    /// Gets or sets the caption; a section's is shown in capitals, a subgroup's as it is.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets the small colour picture (one emoji) before the caption; empty for none.
    /// </summary>
    public string Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this is a group inside a section (the machines of one brand), not a
    /// section of its own.
    /// </summary>
    public bool IsSubgroup
    {
        get => GetValue(IsSubgroupProperty);
        set => SetValue(IsSubgroupProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied += OnApplied;
        ShowCaption();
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
        if (change.Property == TextProperty)
        {
            ShowCaption();
            _line.Classes.Set("always", Text.Length == 0);

            // Not just hidden: the strip's style sets the caption's visibility, a value set here would win over it.
            if (Text.Length == 0)
                Children.Remove(_caption);
            else if (!Children.Contains(_caption))
                Children.Insert(0, _caption);
        }
        else if (change.Property == IsSubgroupProperty)
        {
            _caption.Classes.Set("sub", IsSubgroup);
            _line.Classes.Set("sub", IsSubgroup);
            ShowCaption();
        }
        else if (change.Property == PictureProperty)
        {
            ShowCaption();
        }
    }

    private void OnApplied(string themeId)
    {
        ShowCaption();
    }

    private void ShowCaption()
    {
        string name = IsSubgroup ? Text : Text.ToUpperInvariant();
        bool picture = Picture.Length != 0 && ThemeManager.Instance.ColouredIcons;
        _caption.Text = picture ? Picture + "  " + name : name;

        // A screen reader says the name only, not the picture.
        AutomationProperties.SetName(_caption, Text);
    }
}

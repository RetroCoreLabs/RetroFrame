//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Controls;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The start of a group in the side panel: a small caption while the panel is open, a thin line while it is a strip.
/// </summary>
/// <remarks>
/// With no <see cref="Text"/> it is a thin line in both states.
/// </remarks>
public sealed class SideNavGroup : Panel
{
    /// <summary>
    /// Defines the <see cref="Text"/> property.
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<SideNavGroup, string>(nameof(Text), string.Empty);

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
    /// Gets or sets the caption; it is shown in capitals.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
        {
            _caption.Text = Text.ToUpperInvariant();
            _line.Classes.Set("always", Text.Length == 0);

            // Not just hidden: the strip's style sets the caption's visibility, a value set here would win over it.
            if (Text.Length == 0)
                Children.Remove(_caption);
            else if (!Children.Contains(_caption))
                Children.Insert(0, _caption);
        }
    }
}

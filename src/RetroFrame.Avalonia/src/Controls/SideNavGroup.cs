//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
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

    /// <summary>
    /// Defines the <see cref="CanFold"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> CanFoldProperty =
        AvaloniaProperty.Register<SideNavGroup, bool>(nameof(CanFold));

    /// <summary>
    /// Defines the <see cref="IsExpanded"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<SideNavGroup, bool>(nameof(IsExpanded), true, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Raised (bubbling) when the group is folded or opened, so the side menu shows or hides its rows.
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> FoldedEvent =
        RoutedEvent.Register<SideNavGroup, RoutedEventArgs>(nameof(Folded), RoutingStrategies.Bubble);

    private readonly TextBlock _caption;
    private readonly Button _head;
    private readonly Path _chevron;
    private readonly Border _line;

    /// <summary>
    /// Initializes a new instance of the <see cref="SideNavGroup"/> class.
    /// </summary>
    public SideNavGroup()
    {
        _caption = new TextBlock();
        _caption.Classes.Add("nav-group");

        // The caption sits in a button, which only takes clicks and focus when the group can fold.
        _chevron = LineIcons.Make(LineIcons.ChevronDown);
        _chevron.Classes.Add("nav-chevron");
        _chevron.IsVisible = false;
        Grid head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(_chevron, 1);
        head.Children.Add(_caption);
        head.Children.Add(_chevron);
        _head = new Button { Content = head, Name = "GroupHead", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, IsHitTestVisible = false, Focusable = false };
        _head.Classes.Add("nav-group-head");
        _head.Click += (_, _) => SetCurrentValue(IsExpandedProperty, !IsExpanded);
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

    /// <summary>
    /// Raised when the group is folded or opened.
    /// </summary>
    public event System.EventHandler<RoutedEventArgs>? Folded
    {
        add => AddHandler(FoldedEvent, value);
        remove => RemoveHandler(FoldedEvent, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a click on the caption folds the group: its rows are hidden, also in the
    /// strip, until it is opened again.
    /// </summary>
    public bool CanFold
    {
        get => GetValue(CanFoldProperty);
        set => SetValue(CanFoldProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the group's rows are shown; false folds it (only when
    /// <see cref="CanFold"/>).
    /// </summary>
    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>
    /// Gets a value indicating whether the group's rows are hidden now.
    /// </summary>
    internal bool IsFolded => CanFold && !IsExpanded;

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
                Children.Remove(_head);
            else if (!Children.Contains(_head))
                Children.Insert(0, _head);
        }
        else if (change.Property == CanFoldProperty || change.Property == IsExpandedProperty)
        {
            _head.IsHitTestVisible = CanFold;
            _head.Focusable = CanFold;
            _chevron.IsVisible = CanFold;
            _chevron.Classes.Set("folded", IsFolded);
            ShowCaption();
            RaiseEvent(new RoutedEventArgs(FoldedEvent, this));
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

        // A screen reader says the name only, not the picture, and whether it is folded.
        AutomationProperties.SetName(_caption, Text);
        AutomationProperties.SetName(_head, CanFold ? Text + (IsExpanded ? ", open" : ", folded") : Text);
        ToolTip.SetTip(_head, CanFold ? (IsExpanded ? "Fold " : "Open ") + Text : null);
    }
}

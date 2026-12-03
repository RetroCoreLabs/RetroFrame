//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The side panel as one ready-made part: filter box and grouping choice at the top, the rows, and a description at the
/// bottom.
/// </summary>
/// <remarks>
/// <para><b>Parts (UI style guide sections 3 and 14)</b></para>
/// Top to bottom; a part an app does not use takes no space:
///  - the filter box (<see cref="ShowFilter"/>): shows only the rows whose name holds the text. Esc empties it.
///  - the grouping choice (<see cref="Groupings"/>): the app gives new <see cref="Rows"/> when
///    <see cref="Grouping"/> changes.
///  - the rows, which scroll: usually a stack of <see cref="SideNavGroup"/> and <see cref="SideNavItem"/>.
///  - the description of the chosen row (<see cref="Description"/>), at most two fifths of the height.
/// Put it in <see cref="AppFrame.SidePanel"/>. In the narrow strip only the rows are shown, and all of them: a filter
/// nobody can see must not hide a row that needs attention.
/// </remarks>
public sealed class SideMenu : UserControl
{
    /// <summary>
    /// Defines the <see cref="ShowFilter"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> ShowFilterProperty =
        AvaloniaProperty.Register<SideMenu, bool>(nameof(ShowFilter));

    /// <summary>
    /// Defines the <see cref="FilterHint"/> property.
    /// </summary>
    public static readonly StyledProperty<string> FilterHintProperty =
        AvaloniaProperty.Register<SideMenu, string>(nameof(FilterHint), "Filter");

    /// <summary>
    /// Defines the <see cref="FilterText"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> FilterTextProperty =
        AvaloniaProperty.Register<SideMenu, string?>(nameof(FilterText), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="Groupings"/> property.
    /// </summary>
    public static readonly StyledProperty<IReadOnlyList<string>?> GroupingsProperty =
        AvaloniaProperty.Register<SideMenu, IReadOnlyList<string>?>(nameof(Groupings));

    /// <summary>
    /// Defines the <see cref="Grouping"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> GroupingProperty =
        AvaloniaProperty.Register<SideMenu, string?>(nameof(Grouping), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="Rows"/> property.
    /// </summary>
    public static readonly StyledProperty<Control?> RowsProperty =
        AvaloniaProperty.Register<SideMenu, Control?>(nameof(Rows));

    /// <summary>
    /// Defines the <see cref="Description"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> DescriptionProperty =
        AvaloniaProperty.Register<SideMenu, object?>(nameof(Description));

    private readonly TextBox _filter;
    private readonly ComboBox _grouping;
    private readonly TextBlock _nothing;
    private readonly Border _description;
    private readonly ScrollViewer _descriptionScroll;

    // What the filter hides; disposing one gives the row back the visibility the app set or bound.
    private readonly List<IDisposable> _hidden = new List<IDisposable>();
    private bool _narrow;

    /// <summary>
    /// Initializes a new instance of the <see cref="SideMenu"/> class.
    /// </summary>
    public SideMenu()
    {
        _filter = new TextBox { Name = "SideMenuFilter", Margin = new Thickness(0, 0, 0, 8), MinWidth = 0 };
        _filter[!TextBox.PlaceholderTextProperty] = this[!FilterHintProperty];
        _filter[!AutomationProperties.NameProperty] = this[!FilterHintProperty];
        _filter[!!TextBox.TextProperty] = this[!!FilterTextProperty];
        _filter.KeyDown += OnFilterKeyDown;

        _grouping = new ComboBox { Name = "SideMenuGrouping", Margin = new Thickness(0, 0, 0, 8), MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(_grouping, "Group by");
        ToolTip.SetTip(_grouping, "Group by");
        _grouping[!ItemsControl.ItemsSourceProperty] = this[!GroupingsProperty];
        _grouping[!!SelectingItemsControl.SelectedItemProperty] = this[!!GroupingProperty];

        _nothing = new TextBlock { Name = "SideMenuNothing", Text = "Nothing matches the filter.", Margin = new Thickness(8, 4), TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        _nothing.Classes.Add("help");

        ContentControl rows = new ContentControl();
        rows[!ContentProperty] = this[!RowsProperty];
        StackPanel list = new StackPanel();
        list.Children.Add(rows);
        list.Children.Add(_nothing);
        ScrollViewer scroll = new ScrollViewer { Name = "SideMenuScroll", Content = list, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

        ContentControl text = new ContentControl();
        text[!ContentProperty] = this[!DescriptionProperty];
        _descriptionScroll = new ScrollViewer { Content = text, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        _description = new Border { Name = "SideMenuDescription", Child = _descriptionScroll };
        _description.Classes.Add("nav-description");

        DockPanel root = new DockPanel();
        DockPanel.SetDock(_filter, Dock.Top);
        DockPanel.SetDock(_grouping, Dock.Top);
        DockPanel.SetDock(_description, Dock.Bottom);
        root.Children.Add(_filter);
        root.Children.Add(_grouping);
        root.Children.Add(_description);
        root.Children.Add(scroll);
        Content = root;
        ShowParts();
        ApplyFilter();
        AddHandler(SideNavGroup.FoldedEvent, OnFolded);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the filter box is shown.
    /// </summary>
    public bool ShowFilter
    {
        get => GetValue(ShowFilterProperty);
        set => SetValue(ShowFilterProperty, value);
    }

    /// <summary>
    /// Gets or sets the grey text in the empty filter box ("Filter machines").
    /// </summary>
    public string FilterHint
    {
        get => GetValue(FilterHintProperty);
        set => SetValue(FilterHintProperty, value);
    }

    /// <summary>
    /// Gets or sets the filter; empty shows every row.
    /// </summary>
    public string? FilterText
    {
        get => GetValue(FilterTextProperty);
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the ways the rows can be grouped ("CPU", "Brand", "Alphabetical"); null or empty hides the choice.
    /// </summary>
    public IReadOnlyList<string>? Groupings
    {
        get => GetValue(GroupingsProperty);
        set => SetValue(GroupingsProperty, value);
    }

    /// <summary>
    /// Gets or sets the chosen way of grouping, one of <see cref="Groupings"/>.
    /// </summary>
    public string? Grouping
    {
        get => GetValue(GroupingProperty);
        set => SetValue(GroupingProperty, value);
    }

    /// <summary>
    /// Gets or sets the rows, usually a stack of <see cref="SideNavGroup"/> and <see cref="SideNavItem"/>. Give a new
    /// control to change them, so the filter and the selected row are shown again.
    /// </summary>
    public Control? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    /// <summary>
    /// Gets or sets what is shown at the bottom about the chosen row; null hides it.
    /// </summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Told by the frame whether the panel is the narrow strip.
    /// </summary>
    /// <param name="narrow">
    /// True for the strip.
    /// </param>
    internal void SetNarrow(bool narrow)
    {
        if (_narrow == narrow)
            return;
        _narrow = narrow;
        ShowParts();
        ApplyFilter();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        this.FindAncestorOfType<AppFrame>()?.MenuAttached();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FilterTextProperty || change.Property == ShowFilterProperty)
        {
            ShowParts();
            ApplyFilter();
        }
        else if (change.Property == RowsProperty)
        {
            ApplyFilter();
            this.FindAncestorOfType<AppFrame>()?.MenuAttached();
        }
        else if (change.Property == GroupingsProperty || change.Property == DescriptionProperty)
        {
            ShowParts();
        }
        else if (change.Property == BoundsProperty)
        {
            _descriptionScroll.MaxHeight = Math.Max(0, Bounds.Height * 0.4);
        }
    }

    private static void Collect(Control control, List<Control> into)
    {
        if (control is SideNavItem || control is SideNavGroup)
        {
            into.Add(control);
        }
        else if (control is Panel panel)
        {
            for (int i = 0; i < panel.Children.Count; i++)
                Collect(panel.Children[i], into);
        }
        else if (control is ContentControl cc && cc.Content is Control inner)
        {
            Collect(inner, into);
        }
        else if (control is Decorator d && d.Child != null)
        {
            Collect(d.Child, into);
        }
    }

    private void ShowParts()
    {
        _filter.IsVisible = ShowFilter && !_narrow;
        _grouping.IsVisible = Groupings != null && Groupings.Count != 0 && !_narrow;
        _description.IsVisible = Description != null && !_narrow;
    }

    private void ApplyFilter()
    {
        for (int i = 0; i < _hidden.Count; i++)
            _hidden[i].Dispose();
        _hidden.Clear();
        _nothing.IsVisible = false;
        if (Rows == null)
            return;
        List<Control> all = new List<Control>();
        Collect(Rows, all);
        string filter = FilterText?.Trim() ?? string.Empty;
        if (filter.Length == 0 || _narrow || !ShowFilter)
        {
            HideFolded(all);
            if (_narrow)
                HideEmptyLines(all);
            return;
        }

        // While filtering, folded groups are looked in too: what is typed is what is looked for.
        bool any = false;

        // Backwards, so a group knows what is left below it. rest[n] is true when a row that still shows belongs to a
        // group of level n or deeper.
        bool[] rest = new bool[2];
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] is SideNavItem item)
            {
                bool match = item.Text.Contains(filter, StringComparison.OrdinalIgnoreCase);
                if (!match)
                    Hide(item);
                else if (item.IsVisible)
                    rest[0] = rest[1] = any = true;
            }
            else if (all[i] is SideNavGroup group)
            {
                int level = group.IsSubgroup ? 1 : 0;
                if (!rest[level])
                    Hide(group);
                rest[1] = false;
                if (level == 0)
                    rest[0] = false;
            }
        }

        _nothing.IsVisible = !any;
    }

    // In the strip a heading is only a line, so one with no row showing under it (empty, or folded) is hidden too:
    // otherwise two lines stack (RetroCommander, 2026-12-03). Open, the heading stays, so it can be opened again.
    private void HideEmptyLines(List<Control> all)
    {
        // Backwards, as in the filter: rest[n] is true when a showing row belongs to a group of level n or deeper.
        bool[] rest = new bool[2];
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] is SideNavItem item)
            {
                if (item.IsVisible)
                    rest[0] = rest[1] = true;
            }
            else if (all[i] is SideNavGroup group)
            {
                int level = group.IsSubgroup ? 1 : 0;
                if (!rest[level] && group.IsVisible)
                    Hide(group);
                rest[1] = false;
                if (level == 0)
                    rest[0] = false;
            }
        }
    }

    // The rows of a folded group, up to the next group at the same level or above, subgroups included.
    private void HideFolded(List<Control> all)
    {
        int foldedAt = -1;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is SideNavGroup group)
            {
                int level = group.IsSubgroup ? 1 : 0;
                if (foldedAt >= 0 && level <= foldedAt)
                    foldedAt = -1;
                if (foldedAt >= 0)
                {
                    Hide(group);
                    continue;
                }

                if (group.IsFolded)
                    foldedAt = level;
            }
            else if (foldedAt >= 0)
            {
                Hide(all[i]);
            }
        }
    }

    private void OnFolded(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        ApplyFilter();
    }

    // Above the value the app set or bound, which is back as it was when the filter is emptied.
    private void Hide(Control control)
    {
        IDisposable? hidden = control.SetValue(IsVisibleProperty, false, BindingPriority.Animation);
        if (hidden != null)
            _hidden.Add(hidden);
    }

    private void OnFilterKeyDown(object? sender, KeyEventArgs e)
    {
        // An empty box leaves Esc to the window.
        if (e.Key != Key.Escape || string.IsNullOrEmpty(FilterText))
            return;
        FilterText = string.Empty;
        e.Handled = true;
    }
}

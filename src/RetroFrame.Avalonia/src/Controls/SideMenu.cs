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
///  - the description of the chosen row (<see cref="Description"/>), at most two fifths of the height. With a
///    <see cref="DescriptionTitle"/> or <see cref="DescriptionActions"/> it gets a title line that stays, a fold arrow
///    that folds the details to that line, and an upper edge that can be dragged (section 3). The app saves
///    <see cref="IsDescriptionFolded"/> and <see cref="DescriptionHeight"/> when <see cref="DescriptionLayoutChanged"/>
///    is raised, and gives them back at start.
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

    /// <summary>
    /// Defines the <see cref="DescriptionTitle"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> DescriptionTitleProperty =
        AvaloniaProperty.Register<SideMenu, object?>(nameof(DescriptionTitle));

    /// <summary>
    /// Defines the <see cref="DescriptionActions"/> property.
    /// </summary>
    public static readonly StyledProperty<Control?> DescriptionActionsProperty =
        AvaloniaProperty.Register<SideMenu, Control?>(nameof(DescriptionActions));

    /// <summary>
    /// Defines the <see cref="IsDescriptionFolded"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsDescriptionFoldedProperty =
        AvaloniaProperty.Register<SideMenu, bool>(nameof(IsDescriptionFolded), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="DescriptionHeight"/> property.
    /// </summary>
    public static readonly StyledProperty<double> DescriptionHeightProperty =
        AvaloniaProperty.Register<SideMenu, double>(nameof(DescriptionHeight), double.NaN, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The lowest the details under the description's title line can be dragged, in pixels.
    /// </summary>
    public const double MinDescriptionHeight = 40;

    private readonly TextBox _filter;
    private readonly ComboBox _grouping;
    private readonly TextBlock _nothing;
    private readonly Border _description;
    private readonly ScrollViewer _descriptionScroll;
    private readonly Thumb _descriptionEdge;
    private readonly Grid _descriptionHead;
    private readonly Button _descriptionFold;
    private readonly ContentControl _descriptionActions;

    // What the filter hides; disposing one gives the row back the visibility the app set or bound.
    private readonly List<IDisposable> _hidden = new List<IDisposable>();
    private bool _narrow;

    /// <summary>
    /// Told when the user folds or opens the description, or finishes dragging its upper edge.
    /// </summary>
    /// <param name="folded">
    /// True when only the title line shows.
    /// </param>
    /// <param name="height">
    /// The height of the details in pixels, or <see cref="double.NaN"/> when it was never dragged.
    /// </param>
    public delegate void DescriptionLayoutChangedHandler(bool folded, double height);

    /// <summary>
    /// Raised when the user folds or opens the description, or finishes dragging its upper edge, so the app can save
    /// both in its own settings at once (UI style guide section 3: "both are remembered"). RetroFrame stores nothing.
    /// Not raised when the app sets <see cref="IsDescriptionFolded"/> or <see cref="DescriptionHeight"/> itself.
    /// </summary>
    public event DescriptionLayoutChangedHandler? DescriptionLayoutChanged;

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
        _descriptionScroll = new ScrollViewer { Name = "SideMenuDescriptionDetails", Content = text, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

        // The title line (UI style guide section 3): the fold arrow, the chosen row's name and the app's buttons
        // (RetroCore's Start). It stays when the details are folded. Shown only when the app gives a title or buttons,
        // so an app that only fills Description keeps the plain part it had.
        _descriptionFold = new Button { Name = "SideMenuDescriptionFold", Content = LineIcons.Make(LineIcons.ChevronDown), VerticalAlignment = VerticalAlignment.Center };
        _descriptionFold.Classes.Add("icon");
        _descriptionFold.Click += OnDescriptionFoldClick;
        ContentControl title = new ContentControl { Name = "SideMenuDescriptionTitle", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        title[!ContentProperty] = this[!DescriptionTitleProperty];
        _descriptionActions = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        _descriptionActions[!ContentProperty] = this[!DescriptionActionsProperty];
        _descriptionHead = new Grid { Name = "SideMenuDescriptionHead", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(title, 1);
        Grid.SetColumn(_descriptionActions, 2);
        _descriptionHead.Children.Add(_descriptionFold);
        _descriptionHead.Children.Add(title);
        _descriptionHead.Children.Add(_descriptionActions);

        // The upper edge: dragging it up makes the details higher, down makes them lower.
        _descriptionEdge = new Thumb { Name = "SideMenuDescriptionEdge", Height = 6, Cursor = new Cursor(StandardCursorType.SizeNorthSouth) };
        _descriptionEdge.Classes.Add("nav-description-edge");
        ToolTip.SetTip(_descriptionEdge, "Drag to make the description higher or lower");
        _descriptionEdge.DragDelta += OnDescriptionEdgeDragDelta;
        _descriptionEdge.DragCompleted += OnDescriptionEdgeDragCompleted;

        // Row 0 the edge, row 1 the title line, row 2 the details.
        Grid part = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        Grid.SetRow(_descriptionHead, 1);
        Grid.SetRow(_descriptionScroll, 2);
        part.Children.Add(_descriptionEdge);
        part.Children.Add(_descriptionHead);
        part.Children.Add(_descriptionScroll);
        _description = new Border { Name = "SideMenuDescription", Child = part };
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
    /// Gets or sets the chosen row's name on the title line of the description, the line that stays when it is
    /// folded; null with no <see cref="DescriptionActions"/> leaves out the title line, the fold arrow and the drag edge.
    /// </summary>
    public object? DescriptionTitle
    {
        get => GetValue(DescriptionTitleProperty);
        set => SetValue(DescriptionTitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the buttons at the right end of the description's title line (for example Start).
    /// </summary>
    public Control? DescriptionActions
    {
        get => GetValue(DescriptionActionsProperty);
        set => SetValue(DescriptionActionsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the description is folded to its title line. The app sets the saved
    /// value at start; a click on the arrow changes it and raises <see cref="DescriptionLayoutChanged"/>.
    /// </summary>
    public bool IsDescriptionFolded
    {
        get => GetValue(IsDescriptionFoldedProperty);
        set => SetValue(IsDescriptionFoldedProperty, value);
    }

    /// <summary>
    /// Gets or sets the height of the details under the title line in pixels; <see cref="double.NaN"/> (the default)
    /// lets them take the height they need. Kept between <see cref="MinDescriptionHeight"/> and two fifths of the
    /// menu's height when shown. Dragging the upper edge changes it and raises <see cref="DescriptionLayoutChanged"/>.
    /// </summary>
    public double DescriptionHeight
    {
        get => GetValue(DescriptionHeightProperty);
        set => SetValue(DescriptionHeightProperty, value);
    }

    /// <summary>
    /// Folds the description to its title line, or opens it again, as a click on its arrow does.
    /// </summary>
    /// <returns>
    /// True when it is now folded.
    /// </returns>
    public bool ToggleDescriptionFold()
    {
        IsDescriptionFolded = !IsDescriptionFolded;
        DescriptionLayoutChanged?.Invoke(IsDescriptionFolded, DescriptionHeight);
        return IsDescriptionFolded;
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
        else if (change.Property == GroupingsProperty || change.Property == DescriptionProperty
            || change.Property == DescriptionTitleProperty || change.Property == DescriptionActionsProperty
            || change.Property == IsDescriptionFoldedProperty)
        {
            ShowParts();
        }
        else if (change.Property == DescriptionHeightProperty)
        {
            ShowDescriptionHeight();
        }
        else if (change.Property == BoundsProperty)
        {
            _descriptionScroll.MaxHeight = Math.Max(0, Bounds.Height * 0.4);
            ShowDescriptionHeight();
        }
    }

    private void OnDescriptionFoldClick(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        ToggleDescriptionFold();
    }

    private void OnDescriptionEdgeDragDelta(object? sender, VectorEventArgs e)
    {
        if (IsDescriptionFolded)
            return;
        double now = double.IsNaN(DescriptionHeight) ? _descriptionScroll.Bounds.Height : DescriptionHeight;
        DescriptionHeight = Clamp(now - e.Vector.Y);
    }

    private void OnDescriptionEdgeDragCompleted(object? sender, VectorEventArgs e)
    {
        if (!IsDescriptionFolded && !double.IsNaN(DescriptionHeight))
            DescriptionLayoutChanged?.Invoke(false, DescriptionHeight);
    }

    // Between the lowest height and two fifths of the menu (the most the details may take, as before the fold).
    private double Clamp(double height)
    {
        double most = Math.Max(MinDescriptionHeight, Bounds.Height * 0.4);
        return Math.Clamp(height, MinDescriptionHeight, most);
    }

    private void ShowDescriptionHeight()
    {
        _descriptionScroll.Height = double.IsNaN(DescriptionHeight) || Bounds.Height <= 0 ? double.NaN : Clamp(DescriptionHeight);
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
        bool head = DescriptionTitle != null || DescriptionActions != null;
        _description.IsVisible = (Description != null || head) && !_narrow;
        _descriptionHead.IsVisible = head;
        _descriptionEdge.IsVisible = head && !IsDescriptionFolded;
        _descriptionActions.IsVisible = DescriptionActions != null;
        bool folded = head && IsDescriptionFolded;
        _descriptionScroll.IsVisible = !folded;
        _descriptionScroll.Margin = head ? new Thickness(0, 4, 0, 0) : default;
        string words = folded ? "Show the description" : "Fold the description to one line";
        _descriptionFold.Content = LineIcons.Make(folded ? LineIcons.ChevronRight : LineIcons.ChevronDown);
        AutomationProperties.SetName(_descriptionFold, words);
        ToolTip.SetTip(_descriptionFold, words);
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

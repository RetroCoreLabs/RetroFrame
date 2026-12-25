//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The tool row of an editor app (UI style guide section 18, Ronny 2026-12-06): one row under the title row whose
/// buttons sit in NAMED GROUPS, like the groups of a modern Office app. Put it in <see cref="AppFrame.ToolRow"/>.
/// </summary>
/// <remarks>
/// <para><b>What it draws</b></para>
///  - Each group is its buttons side by side with the group's name small under them, and a thin line after it.
///  - A group made with <c>oneOn</c> holds tools of which only one is on at a time (Select, Place, Wire ...): its
///    toggle buttons switch each other off, and the one that is on cannot be switched off by clicking it again.
///  - When the row is too narrow, whole groups move, from the right, into a "» more" button at the end of the row;
///    a group is never split. The more button's menu has a submenu per moved group, with an entry per button,
///    which does what a click on the button does. The entry's text is the text on the button; a button that shows
///    an icon (class <c>icon</c>, or content that is not text) has its tooltip as the text.
/// Every button should run a named command (section 13), so the MCP server can do the same.
/// </remarks>
public sealed class ToolRow : UserControl
{
    private readonly StackPanel _row;
    private readonly Button _more;
    private readonly List<ToolGroup> _groups = new List<ToolGroup>();
    private readonly List<Border> _groupBoxes = new List<Border>();
    private readonly List<double> _widths = new List<double>();

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolRow"/> class.
    /// </summary>
    public ToolRow()
    {
        _row = new StackPanel { Orientation = Orientation.Horizontal, Name = "ToolGroups" };
        _more = new Button { Content = "» more", Name = "ToolRowMore", IsVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        ToolTip.SetTip(_more, "More tools");
        AutomationProperties.SetName(_more, "More tools");
        _more.Click += (_, _) => OpenMore();
        DockPanel parts = new DockPanel();
        DockPanel.SetDock(_more, Dock.Right);
        parts.Children.Add(_more);
        parts.Children.Add(_row);
        Border box = new Border { Child = parts, Name = "ToolRowBox" };
        box.Classes.Add("tool-row");
        Content = box;
    }

    /// <summary>
    /// Gets the groups, left to right.
    /// </summary>
    public IReadOnlyList<ToolGroup> Groups => _groups;

    /// <summary>
    /// Gets the menu the more button opened last, for a test or an MCP command; null before any.
    /// </summary>
    public ContextMenu? LastMoreMenu { get; private set; }

    /// <summary>
    /// Adds a named group of buttons at the right end of the row.
    /// </summary>
    /// <param name="name">
    /// The group's name, shown small under its buttons ("Edit", "Tools", "Zoom").
    /// </param>
    /// <param name="oneOn">
    /// True for tools of which only one is on at a time; its toggle buttons then switch each other off.
    /// </param>
    /// <param name="items">
    /// The group's buttons, usually icon buttons 16 in a 24 square with a tooltip.
    /// </param>
    /// <returns>
    /// The new group.
    /// </returns>
    public ToolGroup AddGroup(string name, bool oneOn, params Control[] items)
    {
        ToolGroup group = new ToolGroup(name, oneOn, items);
        _groups.Add(group);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
        for (int i = 0; i < items.Length; i++)
        {
            buttons.Children.Add(items[i]);
            if (oneOn && items[i] is ToggleButton toggle)
                toggle.IsCheckedChanged += (_, _) => OnToolChecked(group, toggle);
        }

        TextBlock title = new TextBlock { Text = name };
        title.Classes.Add("tool-group-name");
        StackPanel stack = new StackPanel();
        stack.Children.Add(buttons);
        stack.Children.Add(title);
        Border box = new Border { Child = stack, Name = "ToolGroup_" + name };
        box.Classes.Add("tool-group");
        _groupBoxes.Add(box);
        _widths.Add(0);
        _row.Children.Add(box);
        InvalidateMeasure();
        return group;
    }

    /// <summary>
    /// Gets a value indicating whether a group shows in the row, false while it has moved into the more menu.
    /// </summary>
    /// <param name="name">
    /// The group's name.
    /// </param>
    /// <returns>
    /// True while the group is in the row.
    /// </returns>
    public bool IsGroupShown(string name)
    {
        for (int i = 0; i < _groups.Count; i++)
        {
            if (_groups[i].Name == name)
                return _groupBoxes[i].IsVisible;
        }

        return false;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // Every group's own width, measured while it shows; a hidden control measures as nothing.
        for (int i = 0; i < _groupBoxes.Count; i++)
        {
            Border box = _groupBoxes[i];
            bool was = box.IsVisible;
            box.IsVisible = true;
            box.Measure(Size.Infinity);
            _widths[i] = box.DesiredSize.Width;
            box.IsVisible = was;
        }

        Fit(availableSize.Width);
        return base.MeasureOverride(availableSize);
    }

    // Shows the groups from the left while they fit; the rest move into the more menu, whole.
    private void Fit(double width)
    {
        if (double.IsInfinity(width) || double.IsNaN(width))
        {
            for (int i = 0; i < _groupBoxes.Count; i++)
                _groupBoxes[i].IsVisible = true;
            _more.IsVisible = false;
            return;
        }

        double all = 0;
        for (int i = 0; i < _widths.Count; i++)
            all += _widths[i];

        // The row's own padding (8 each side in the style).
        double room = width - 16;
        if (all <= room)
        {
            for (int i = 0; i < _groupBoxes.Count; i++)
                _groupBoxes[i].IsVisible = true;
            _more.IsVisible = false;
            return;
        }

        _more.IsVisible = true;
        _more.Measure(Size.Infinity);
        room -= _more.DesiredSize.Width + _more.Margin.Left;
        double used = 0;
        bool full = false;
        for (int i = 0; i < _groupBoxes.Count; i++)
        {
            if (!full && used + _widths[i] <= room)
            {
                used += _widths[i];
                _groupBoxes[i].IsVisible = true;
            }
            else
            {
                // Once one group does not fit, every group after it moves too, so the order stays.
                full = true;
                _groupBoxes[i].IsVisible = false;
            }
        }
    }

    private void OpenMore()
    {
        ContextMenu menu = new ContextMenu { Name = "ToolRowMoreMenu" };
        for (int i = 0; i < _groups.Count; i++)
        {
            if (_groupBoxes[i].IsVisible)
                continue;
            ToolGroup group = _groups[i];
            MenuItem sub = new MenuItem { Header = group.Name };
            for (int k = 0; k < group.Items.Count; k++)
            {
                Control item = group.Items[k];
                MenuItem entry = new MenuItem { Header = MenuText(item), IsEnabled = item.IsEnabled };
                entry.Click += (_, _) => Press(item);
                sub.Items.Add(entry);
            }

            menu.Items.Add(sub);
        }

        LastMoreMenu = menu;
        menu.Open(_more);
    }

    // The text of a button's entry in the more menu. A button with words on it is listed by those words: its
    // tooltip is then a whole sentence about what it does, which is cut off in a menu and names nothing. A button
    // that shows an icon has no words, so its tooltip is its name (an icon button's content may be a letter or a
    // glyph character, hence the class test and not only "the content is text").
    private static string MenuText(Control item)
    {
        if (item is ContentControl holder && holder.Content is string words && words.Length > 0 && !item.Classes.Contains("icon"))
            return words;
        return ToolTip.GetTip(item) as string ?? AutomationProperties.GetName(item) ?? item.Name ?? "Tool";
    }

    // Does what a click on the button does: a toggle flips, a button runs its command or its click.
    private static void Press(Control item)
    {
        if (item is ToggleButton toggle)
        {
            // Flipped, as a click does; in a one-on group the tool that is on stays on (OnToolChecked).
            toggle.IsChecked = !(toggle.IsChecked ?? false);
            return;
        }

        if (item is Button button)
        {
            if (button.Command != null)
            {
                if (button.Command.CanExecute(button.CommandParameter))
                    button.Command.Execute(button.CommandParameter);
                return;
            }

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
    }

    // One tool on at a time: the one switched on switches the others off; the one on cannot be switched off alone.
    private static void OnToolChecked(ToolGroup group, ToggleButton changed)
    {
        if (changed.IsChecked == true)
        {
            for (int i = 0; i < group.Items.Count; i++)
            {
                if (group.Items[i] is ToggleButton other && !ReferenceEquals(other, changed) && other.IsChecked == true)
                    other.IsChecked = false;
            }

            return;
        }

        for (int i = 0; i < group.Items.Count; i++)
        {
            if (group.Items[i] is ToggleButton other && other.IsChecked == true)
                return;
        }

        changed.IsChecked = true;
    }
}

/// <summary>
/// One named group of a <see cref="ToolRow"/>.
/// </summary>
public sealed class ToolGroup
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ToolGroup"/> class.
    /// </summary>
    /// <param name="name">
    /// The group's name.
    /// </param>
    /// <param name="oneOn">
    /// True when only one of its tools is on at a time.
    /// </param>
    /// <param name="items">
    /// Its buttons.
    /// </param>
    public ToolGroup(string name, bool oneOn, IReadOnlyList<Control> items)
    {
        Name = name;
        OneOn = oneOn;
        Items = items;
    }

    /// <summary>
    /// Gets the group's name, shown under its buttons.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets a value indicating whether only one of its tools is on at a time.
    /// </summary>
    public bool OneOn { get; }

    /// <summary>
    /// Gets the group's buttons.
    /// </summary>
    public IReadOnlyList<Control> Items { get; }
}

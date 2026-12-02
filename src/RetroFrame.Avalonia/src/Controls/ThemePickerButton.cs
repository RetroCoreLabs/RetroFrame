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
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The theme picker of every Retro app: a palette icon button for the bottom row that opens the picker pop-up.
/// </summary>
/// <remarks>
/// <para><b>Look and behaviour (UI style guide section 9, "The theme picker")</b></para>
/// The button is a 16 px palette in lines with the tooltip "Theme", pressed while the pop-up is open. The pop-up is
/// 420 wide with its bottom-left corner above the button, corner 10, 1 px border and a shadow. Inside:
///  - the small label "Appearance".
///  - three mode buttons, Light (sun), Dark (moon) and Follow Windows (monitor); the chosen one has an accent border
///    and an accent icon.
///  - a line, then two columns, "Light theme" and "Dark theme", each a plain list of names with one selected. The
///    column in use has an accent "Active" badge and its selected name has a check mark.
/// A click applies and saves at once. The pop-up stays open to try several, and closes on Esc, a click outside or
/// the button again. Arrow keys move through a list; Enter or Space picks. Hover does not preview.
/// <para><b>Built in code</b></para>
/// The whole control is built in C# so an app needs nothing but <c>new ThemePickerButton()</c> or the XAML tag;
/// colours come from the theme through <c>DynamicResource</c> and the classes in RetroFrame.axaml.
/// </remarks>
public sealed class ThemePickerButton : UserControl
{
    private readonly ToggleButton _button;
    private readonly Popup _popup;
    private readonly Button _lightMode;
    private readonly Button _darkMode;
    private readonly Button _followMode;
    private readonly Border _lightBadge;
    private readonly Border _darkBadge;
    private readonly List<ThemeRow> _rows = new List<ThemeRow>();

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemePickerButton"/> class.
    /// </summary>
    public ThemePickerButton()
    {
        _button = new ToggleButton { Content = LineIcons.Make(LineIcons.Palette), Name = "ThemeButton" };
        _button.Classes.Add("icon");
        ToolTip.SetTip(_button, "Theme");
        AutomationProperties.SetName(_button, "Theme");

        _lightMode = ModeButton(LineIcons.Sun, "Light", "ModeLight", ThemeMode.Light);
        _darkMode = ModeButton(LineIcons.Moon, "Dark", "ModeDark", ThemeMode.Dark);
        _followMode = ModeButton(LineIcons.Monitor, "Follow Windows", "ModeFollow", ThemeMode.FollowWindows);

        StackPanel modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        modes.Children.Add(_lightMode);
        modes.Children.Add(_darkMode);
        modes.Children.Add(_followMode);

        _lightBadge = Badge();
        _darkBadge = Badge();
        Grid columns = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*") };
        Control light = Column("Light theme", _lightBadge, true);
        Control dark = Column("Dark theme", _darkBadge, false);
        Grid.SetColumn(dark, 2);
        columns.Children.Add(light);
        columns.Children.Add(dark);

        TextBlock label = new TextBlock { Text = "Appearance", FontSize = 11 };
        label.Classes.Add("muted");

        Border line = new Border { Height = 1 };
        line.Classes.Add("divider");

        StackPanel body = new StackPanel { Spacing = 12 };
        body.Children.Add(label);
        body.Children.Add(modes);
        body.Children.Add(line);
        body.Children.Add(columns);

        Border panel = new Border { Width = 420, Child = body, Name = "ThemePickerPanel" };
        panel.Classes.Add("popup-panel");

        _popup = new Popup
        {
            Child = panel,
            PlacementTarget = _button,
            Placement = PlacementMode.TopEdgeAlignedLeft,
            VerticalOffset = -4,
            IsLightDismissEnabled = true,
        };

        // The button and the pop-up stay in step: the button opens and closes it, and a click outside or Esc
        // closes it and lifts the button.
        _button.IsCheckedChanged += OnButtonChecked;
        _popup.Closed += OnPopupClosed;
        panel.KeyDown += OnPanelKeyDown;

        Panel root = new Panel();
        root.Children.Add(_button);
        root.Children.Add(_popup);
        Content = root;

        ThemeManager.Instance.Applied += OnThemeApplied;
        Show();
    }

    /// <summary>
    /// Gets a value indicating whether the pop-up is open.
    /// </summary>
    public bool IsOpen => _popup.IsOpen;

    /// <summary>
    /// Opens the pop-up (the <c>ui.theme.picker open</c> command).
    /// </summary>
    public void Open()
    {
        _button.IsChecked = true;
    }

    /// <summary>
    /// Closes the pop-up (the <c>ui.theme.picker close</c> command).
    /// </summary>
    public void Close()
    {
        _button.IsChecked = false;
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.Applied -= OnThemeApplied;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied -= OnThemeApplied;
        ThemeManager.Instance.Applied += OnThemeApplied;
        Show();
    }

    private static Border Badge()
    {
        TextBlock text = new TextBlock { Text = "Active", FontSize = 11 };
        text.Classes.Add("on-accent");
        Border badge = new Border { Child = text, Padding = new Thickness(6, 1), CornerRadius = new CornerRadius(6) };
        badge.Classes.Add("accent-badge");
        return badge;
    }

    private Button ModeButton(string icon, string name, string id, ThemeMode mode)
    {
        Button b = new Button { Content = LineIcons.Make(icon), Name = id, Width = 40, Height = 32, MinWidth = 0 };
        b.Classes.Add("mode-choice");
        ToolTip.SetTip(b, name);
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => ThemeManager.Instance.SetMode(mode);
        return b;
    }

    private Control Column(string title, Border badge, bool lightColumn)
    {
        TextBlock heading = new TextBlock { Text = title, FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
        heading.Classes.Add("secondary");
        StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        head.Children.Add(heading);
        head.Children.Add(badge);

        // The rows are buttons: the Up and Down arrows move the focus inside the column (OnPanelKeyDown), Enter or
        // Space presses the focused row, which picks it.
        StackPanel list = new StackPanel { Spacing = 2 };
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i].IsLight != lightColumn)
                continue;
            ThemeRow row = new ThemeRow(themes[i].Id, themes[i].DisplayName);
            _rows.Add(row);
            list.Children.Add(row.Button);
        }

        StackPanel column = new StackPanel { Spacing = 8 };
        column.Children.Add(head);
        column.Children.Add(list);
        return column;
    }

    // Shows the current choice: chosen mode, the selected name in each column, the active column and its check.
    private void Show()
    {
        ThemeManager tm = ThemeManager.Instance;
        _lightMode.Classes.Set("chosen", tm.Mode == ThemeMode.Light);
        _darkMode.Classes.Set("chosen", tm.Mode == ThemeMode.Dark);
        _followMode.Classes.Set("chosen", tm.Mode == ThemeMode.FollowWindows);
        bool dark = tm.IsDarkInUse;
        _lightBadge.IsVisible = !dark;
        _darkBadge.IsVisible = dark;
        for (int i = 0; i < _rows.Count; i++)
        {
            ThemeRow row = _rows[i];
            bool selected = row.Id == tm.LightThemeId || row.Id == tm.DarkThemeId;
            row.Button.Classes.Set("chosen", selected);
            row.Check.IsVisible = row.Id == tm.ActiveThemeId;
        }
    }

    private void OnThemeApplied(string themeId)
    {
        Show();
    }

    private void OnButtonChecked(object? sender, RoutedEventArgs e)
    {
        _popup.IsOpen = _button.IsChecked == true;
    }

    private void OnPopupClosed(object? sender, System.EventArgs e)
    {
        _button.IsChecked = false;
    }

    private void OnPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            _button.Focus();
            e.Handled = true;
            return;
        }

        // Up and Down move the focus to the next name in the same column, stopping at the ends.
        if ((e.Key == Key.Up || e.Key == Key.Down) && e.Source is Control source)
        {
            Button? row = source as Button ?? source.FindAncestorOfType<Button>();
            if (row == null || !row.Classes.Contains("theme-row") || row.Parent is not Panel list)
                return;
            int index = list.Children.IndexOf(row) + (e.Key == Key.Down ? 1 : -1);
            if (index >= 0 && index < list.Children.Count)
                list.Children[index].Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
    }

    // One theme name in a column: a full-width button with the name and a check mark at the right.
    private sealed class ThemeRow
    {
        public ThemeRow(string id, string name)
        {
            Id = id;
            Check = LineIcons.Make(LineIcons.Check);
            Check.Classes.Add("accent-icon");
            TextBlock text = new TextBlock { Text = name, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            Grid content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            Grid.SetColumn(Check, 1);
            content.Children.Add(text);
            content.Children.Add(Check);
            Button = new Button
            {
                Content = content,
                Name = "Theme_" + id,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                MinWidth = 0,
            };
            Button.Classes.Add("theme-row");
            AutomationProperties.SetName(Button, name);
            Button.Click += (_, _) => ThemeManager.Instance.SetTheme(id);
        }

        public string Id { get; }

        public Button Button { get; }

        public global::Avalonia.Controls.Shapes.Path Check { get; }
    }
}

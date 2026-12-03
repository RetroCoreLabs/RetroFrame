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
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The theme choices: the three mode buttons and the two columns of themes. Used in the theme picker's pop-up and in
/// the Appearance section of the settings.
/// </summary>
/// <remarks>
/// UI style guide section 9. A click applies and saves at once. The Up and Down arrows move through a column.
/// </remarks>
public sealed class ThemeChoices : UserControl
{
    private readonly Button _lightMode;
    private readonly Button _darkMode;
    private readonly Button _followMode;
    private readonly Border _lightBadge;
    private readonly Border _darkBadge;
    private readonly List<ThemeRow> _rows = new List<ThemeRow>();
    private readonly StackPanel _lightList = new StackPanel { Spacing = 2 };
    private readonly StackPanel _darkList = new StackPanel { Spacing = 2 };

    private readonly Grid _columns;
    private readonly Control _light;
    private readonly Control _dark;
    private bool _stacked;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeChoices"/> class.
    /// </summary>
    public ThemeChoices()
    {
        _lightMode = ModeButton(LineIcons.Sun, "Light", "ModeLight", ThemeMode.Light);
        _darkMode = ModeButton(LineIcons.Moon, "Dark", "ModeDark", ThemeMode.Dark);
        _followMode = ModeButton(LineIcons.Monitor, "Follow Windows", "ModeFollow", ThemeMode.FollowWindows);

        // Wraps, so in the smallest settings window the last button goes to a new line instead of being cut off
        // (RetroTerm at 640 by 420, its B45).
        WrapPanel modes = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 8, LineSpacing = 8 };
        modes.Children.Add(_lightMode);
        modes.Children.Add(_darkMode);
        modes.Children.Add(_followMode);

        _lightBadge = Badge();
        _darkBadge = Badge();
        _columns = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*"), RowDefinitions = new RowDefinitions("Auto,Auto") };
        _light = Column("Light theme", _lightBadge, true);
        _light.Name = "LightThemes";
        _dark = Column("Dark theme", _darkBadge, false);
        _dark.Name = "DarkThemes";
        Grid columns = _columns;
        columns.Children.Add(_light);
        columns.Children.Add(_dark);
        Stack(false);

        Border line = new Border { Height = 1 };
        line.Classes.Add("divider");

        StackPanel body = new StackPanel { Spacing = 12 };
        body.Children.Add(modes);
        body.Children.Add(line);
        body.Children.Add(columns);
        Content = body;
        KeyDown += OnChoiceKeyDown;

        // Not subscribed here: the theme manager lives for ever, and a handler added before the control is on screen
        // was never taken off again, so a picker that was built but never shown kept its whole window alive (found by
        // RetroCore's test that a closed main window is released). OnAttachedToVisualTree subscribes.
        Show();
    }


    /// <summary>
    /// The width the two theme columns need side by side (two of 192 and the 12 between); below it they stack.
    /// </summary>
    public const double SideBySideWidth = 396;

    /// <inheritdoc/>
    /// <remarks>
    /// The two theme columns stand side by side when they fit, and one under the other when they do not (RetroTerm's
    /// settings in an 800-wide window cut the dark column off, its B44).
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        // The columns share the width and squeeze their names rather than say they do not fit, so the width they were
        // drawn for decides, not what they report.
        Stack(availableSize.Width < SideBySideWidth);
        return base.MeasureOverride(availableSize);
    }

    // Side by side, or the dark column under the light one.
    private void Stack(bool under)
    {
        if (_stacked == under && Grid.GetColumn(_dark) == (under ? 0 : 2))
            return;
        _stacked = under;
        Grid.SetColumn(_dark, under ? 0 : 2);
        Grid.SetRow(_dark, under ? 1 : 0);
        Grid.SetColumnSpan(_light, under ? 3 : 1);
        Grid.SetColumnSpan(_dark, under ? 3 : 1);
        _dark.Margin = under ? new Thickness(0, 12, 0, 0) : default;
    }

    /// <summary>
    /// What a click on a theme does.
    /// </summary>
    /// <param name="themeId">
    /// The theme picked.
    /// </param>
    public delegate void ThemePicked(string themeId);

    /// <summary>
    /// What a click on a mode button does.
    /// </summary>
    /// <param name="mode">
    /// The mode picked.
    /// </param>
    public delegate void ModePicked(ThemeMode mode);

    /// <summary>
    /// Gets or sets what a click on a theme does, for an app that runs its own named command (UI style guide section
    /// 13); null applies and saves the theme directly.
    /// </summary>
    public ThemePicked? PickTheme { get; set; }

    /// <summary>
    /// Gets or sets what a click on a mode button does; null sets the mode directly.
    /// </summary>
    public ModePicked? PickMode { get; set; }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.Applied -= OnThemeApplied;
        ThemeManager.Instance.UserThemeChanged -= OnUserThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied -= OnThemeApplied;
        ThemeManager.Instance.Applied += OnThemeApplied;
        ThemeManager.Instance.UserThemeChanged -= OnUserThemeChanged;
        ThemeManager.Instance.UserThemeChanged += OnUserThemeChanged;

        // Themes may have come or gone while it was off screen.
        OnUserThemeChanged(string.Empty, UserThemeChange.Changed);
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
        b.Click += (_, _) => ChooseMode(mode);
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
        StackPanel list = lightColumn ? _lightList : _darkList;
        Fill(list, lightColumn);

        StackPanel column = new StackPanel { Spacing = 8 };
        column.Children.Add(head);
        column.Children.Add(list);
        return column;
    }

    // The rows of one column, from the theme list as it is now.
    private void Fill(StackPanel list, bool lightColumn)
    {
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i].IsLight != lightColumn)
                continue;
            ThemeRow row = new ThemeRow(this, themes[i].Id, themes[i].DisplayName);
            _rows.Add(row);
            list.Children.Add(row.Button);
        }
    }

    // A user theme was made, renamed or deleted: both columns are filled again.
    private void OnUserThemeChanged(string themeId, UserThemeChange change)
    {
        _rows.Clear();
        _lightList.Children.Clear();
        _darkList.Children.Clear();
        Fill(_lightList, true);
        Fill(_darkList, false);
        Show();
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

    private void ChooseMode(ThemeMode mode)
    {
        if (PickMode != null)
            PickMode(mode);
        else
            ThemeManager.Instance.SetMode(mode);
    }

    private void ChooseTheme(string themeId)
    {
        if (PickTheme != null)
            PickTheme(themeId);
        else
            ThemeManager.Instance.SetTheme(themeId);
    }

    private void OnThemeApplied(string themeId)
    {
        Show();
    }

    private void OnChoiceKeyDown(object? sender, KeyEventArgs e)
    {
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
        public ThemeRow(ThemeChoices owner, string id, string name)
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
            Button.Click += (_, _) => owner.ChooseTheme(id);
        }

        public string Id { get; }

        public Button Button { get; }

        public global::Avalonia.Controls.Shapes.Path Check { get; }
    }
}

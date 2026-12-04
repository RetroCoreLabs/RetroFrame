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
/// The theme choices: the three mode buttons, a Light theme or Dark theme switch, and the themes as picture tiles in
/// foldable groups. Used in the theme picker's pop-up and in the Appearance section of the settings.
/// </summary>
/// <remarks>
/// UI style guide section 9 (picture tiles: Ronny, 2026-12-04, drawing C). A click applies and saves at once. The arrow
/// keys move between the tiles of a group, Enter or Space picks.
/// </remarks>
public sealed class ThemeChoices : UserControl
{
    /// <summary>
    /// The width three tiles need side by side, with the gaps; the settings page uses it as its widest.
    /// </summary>
    public const double SideBySideWidth = 396;

    // Tiles per row (guide section 9).
    private const int PerRow = 3;

    private readonly Button _lightMode;
    private readonly Button _darkMode;
    private readonly Button _followMode;
    private readonly Button _showLight;
    private readonly Button _showDark;
    private readonly Border _lightBadge;
    private readonly Border _darkBadge;
    private readonly StackPanel _groups = new StackPanel { Spacing = 10, Name = "ThemeGroups" };
    private readonly TextBlock _footer = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
    private readonly List<ThemeTile> _tiles = new List<ThemeTile>();

    // Which list is shown: true for the light themes. Starts on the one in use.
    private bool _lightShown;

    // True while a tile of this control is being picked: the list then stays where the user is looking, even in
    // Follow Windows, where a tile of the other list does not change the theme in use.
    private bool _picking;

    // The width each tile is drawn at: 124, or less when three, two or even one do not fit (RetroTerm's smallest
    // settings window gives the card 139).
    private double _tileWidth = ThemeTile.Width;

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

        // The switch: which list of themes is shown. The one in use carries the "Active" badge.
        _lightBadge = Badge();
        _darkBadge = Badge();
        _showLight = ListButton("Light theme", "LightThemes", _lightBadge, true);
        _showDark = ListButton("Dark theme", "DarkThemes", _darkBadge, false);
        // Wraps, so in the smallest settings window Dark theme goes under Light theme instead of being cut off.
        WrapPanel lists = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 4, LineSpacing = 4 };
        lists.Classes.Add("theme-list-switch");
        lists.Children.Add(_showLight);
        lists.Children.Add(_showDark);

        Border line = new Border { Height = 1 };
        line.Classes.Add("divider");

        _footer.Classes.Add("secondary");
        Button edit = new Button { Content = "Edit themes...", Name = "EditThemes", Padding = new Thickness(4, 0), MinWidth = 0 };
        edit.Classes.Add("link");
        edit.Click += (_, _) => EditThemesRequested?.Invoke();
        DockPanel footer = new DockPanel();
        DockPanel.SetDock(edit, Dock.Right);
        footer.Children.Add(edit);
        footer.Children.Add(_footer);

        StackPanel body = new StackPanel { Spacing = 12 };
        body.Children.Add(modes);
        body.Children.Add(line);
        body.Children.Add(lists);
        body.Children.Add(_groups);
        body.Children.Add(footer);
        Content = body;
        KeyDown += OnChoiceKeyDown;

        // Not subscribed here: the theme manager lives for ever, and a handler added before the control is on screen
        // was never taken off again, so a picker that was built but never shown kept its whole window alive (found by
        // RetroCore's test that a closed main window is released). OnAttachedToVisualTree subscribes.
        _lightShown = !ThemeManager.Instance.IsDarkInUse;
        Fill();
        Show();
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
    /// Asks the app to open the theme editor.
    /// </summary>
    public delegate void EditThemes();

    /// <summary>
    /// Occurs when "+ New theme" or "Edit themes..." is clicked; the app opens its theme editor (Settings, Appearance).
    /// </summary>
    public event EditThemes? EditThemesRequested;

    /// <summary>
    /// Gets or sets what a click on a theme does, for an app that runs its own named command (UI style guide section
    /// 13); null applies and saves the theme directly.
    /// </summary>
    public ThemePicked? PickTheme { get; set; }

    /// <summary>
    /// Gets or sets what a click on a mode button does; null sets the mode directly.
    /// </summary>
    public ModePicked? PickMode { get; set; }

    /// <summary>
    /// Gets or sets whether the light themes are shown (true) or the dark ones; it starts on the list in use.
    /// </summary>
    public bool LightShown
    {
        get => _lightShown;
        set
        {
            if (_lightShown == value)
                return;
            _lightShown = value;
            Fill();
            Show();
        }
    }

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

        // Themes may have come or gone while it was off screen; it opens on the list in use.
        _lightShown = !ThemeManager.Instance.IsDarkInUse;
        Fill();
        Show();
    }

    private static Border Badge()
    {
        TextBlock text = new TextBlock { Text = "Active", FontSize = 11 };
        text.Classes.Add("on-accent");
        Border badge = new Border { Child = text, Padding = new Thickness(6, 1), CornerRadius = new CornerRadius(6), VerticalAlignment = VerticalAlignment.Center };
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

    private Button ListButton(string title, string id, Border badge, bool light)
    {
        StackPanel content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        content.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        content.Children.Add(badge);
        Button b = new Button { Content = content, Name = id, MinWidth = 0 };
        b.Classes.Add("list-choice");
        AutomationProperties.SetName(b, title);
        b.Click += (_, _) => LightShown = light;
        return b;
    }

    // The groups and tiles of the list shown, from the theme list as it is now. A group with no theme in this list is
    // left out, except Your themes, which always ends with the "+ New theme" tile.
    private void Fill()
    {
        _tiles.Clear();
        _groups.Children.Clear();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        string[] groups = ThemeGroups.All;
        for (int g = 0; g < groups.Length; g++)
        {
            string group = groups[g];
            WrapPanel tiles = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 6, LineSpacing = 6, Name = "Tiles_" + Safe(group) };
            int count = 0;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].IsLight != _lightShown || themes[i].Group != group)
                    continue;
                ThemeTile tile = new ThemeTile(this, themes[i]);
                tile.Button.Width = _tileWidth;
                _tiles.Add(tile);
                tiles.Children.Add(tile.Button);
                count++;
            }

            bool yours = group == ThemeGroups.Yours;
            if (count == 0 && !yours)
                continue;
            if (yours)
                tiles.Children.Add(NewThemeTile());
            _groups.Children.Add(Group(group, count, tiles));
        }
    }

    // One group: a header button with the name, the count and a fold arrow, and its tiles under it.
    private Control Group(string group, int count, WrapPanel tiles)
    {
        bool folded = ThemeManager.Instance.IsGroupFolded(group);
        tiles.IsVisible = !folded;
        global::Avalonia.Controls.Shapes.Path arrow = LineIcons.Make(folded ? LineIcons.ChevronRight : LineIcons.ChevronDown);
        TextBlock name = new TextBlock { Text = group, FontSize = 12, FontWeight = global::Avalonia.Media.FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        TextBlock number = new TextBlock { Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture), FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Name = "Count_" + Safe(group) };
        number.Classes.Add("secondary");
        StackPanel headContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        headContent.Children.Add(arrow);
        headContent.Children.Add(name);
        headContent.Children.Add(number);
        Button head = new Button { Content = headContent, Name = "Group_" + Safe(group), MinWidth = 0, Padding = new Thickness(2) };
        head.Classes.Add("group-head");
        AutomationProperties.SetName(head, group);
        head.Click += (_, _) =>
        {
            bool fold = tiles.IsVisible;
            tiles.IsVisible = !fold;
            arrow.Data = global::Avalonia.Media.Geometry.Parse(fold ? LineIcons.ChevronRight : LineIcons.ChevronDown);
            ThemeManager.Instance.SetGroupFolded(group, fold);
        };
        StackPanel part = new StackPanel { Spacing = 6 };
        part.Children.Add(head);
        part.Children.Add(tiles);
        return part;
    }

    // The dashed tile at the end of Your themes; it opens the theme editor.
    private Button NewThemeTile()
    {
        StackPanel content = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        global::Avalonia.Controls.Shapes.Path plus = LineIcons.Make(LineIcons.Plus);
        plus.HorizontalAlignment = HorizontalAlignment.Center;
        content.Children.Add(plus);
        content.Children.Add(new TextBlock { Text = "New theme", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center });
        Button b = new Button { Content = content, Name = "NewThemeTile", Width = _tileWidth, Height = ThemeTile.Height, MinWidth = 0 };
        b.Classes.Add("new-theme-tile");
        AutomationProperties.SetName(b, "New theme");
        b.Click += (_, _) => EditThemesRequested?.Invoke();
        return b;
    }

    // A group name as part of a control name: letters only.
    private static string Safe(string group)
    {
        return group.Replace(" ", string.Empty, System.StringComparison.Ordinal);
    }

    // A user theme was made, renamed, moved or deleted: the tiles are made again.
    private void OnUserThemeChanged(string themeId, UserThemeChange change)
    {
        Fill();
        Show();
    }

    // Shows the current choice: chosen mode, which list is shown, the badge on the list in use, the chosen tiles.
    private void Show()
    {
        ThemeManager tm = ThemeManager.Instance;
        _lightMode.Classes.Set("chosen", tm.Mode == ThemeMode.Light);
        _darkMode.Classes.Set("chosen", tm.Mode == ThemeMode.Dark);
        _followMode.Classes.Set("chosen", tm.Mode == ThemeMode.FollowWindows);
        bool dark = tm.IsDarkInUse;
        _lightBadge.IsVisible = !dark;
        _darkBadge.IsVisible = dark;
        _showLight.Classes.Set("chosen", _lightShown);
        _showDark.Classes.Set("chosen", !_lightShown);
        for (int i = 0; i < _tiles.Count; i++)
            _tiles[i].Button.Classes.Set("chosen", _tiles[i].Id == tm.LightThemeId || _tiles[i].Id == tm.DarkThemeId);
        _footer.Text = (_lightShown ? "Light" : "Dark") + " themes, " + _tiles.Count + " shown";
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
        _picking = true;
        try
        {
            if (PickTheme != null)
                PickTheme(themeId);
            else
                ThemeManager.Instance.SetTheme(themeId);
        }
        finally
        {
            _picking = false;
        }
    }

    // A theme was applied. When it came from somewhere else (a command, the other picker, Windows switching), the
    // switch follows the list in use (guide section 9); a click on a tile here leaves the list as it is.
    private void OnThemeApplied(string themeId)
    {
        bool inUse = !ThemeManager.Instance.IsDarkInUse;
        if (!_picking && inUse != _lightShown)
        {
            _lightShown = inUse;
            Fill();
        }

        Show();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The tiles shrink to fit the width given: three per row at 124 when there is room, otherwise as many as fit,
    /// never wider than the width (RetroTerm's smallest settings window).
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = availableSize.Width;
        if (!double.IsInfinity(width))
        {
            const double gap = 6;
            const double tileSpace = ThemeTile.Width + 6;
            int columns = System.Math.Clamp((int)((width + gap) / tileSpace), 1, PerRow);
            double tile = System.Math.Min(ThemeTile.Width, (width - (gap * (columns - 1)) - 1) / columns);
            tile = System.Math.Max(40, System.Math.Floor(tile));
            if (System.Math.Abs(tile - _tileWidth) > 0.5)
            {
                _tileWidth = tile;
                for (int i = 0; i < _tiles.Count; i++)
                    _tiles[i].Button.Width = tile;
                SetNewTileWidth(tile);
            }
        }

        return base.MeasureOverride(availableSize);
    }

    // The "+ New theme" tile takes the same width as the others.
    private void SetNewTileWidth(double width)
    {
        for (int g = 0; g < _groups.Children.Count; g++)
        {
            if (_groups.Children[g] is not Panel part || part.Children.Count < 2 || part.Children[1] is not WrapPanel tiles)
                continue;
            for (int i = 0; i < tiles.Children.Count; i++)
            {
                if (tiles.Children[i] is Button b && b.Name == "NewThemeTile")
                    b.Width = width;
            }
        }
    }

    private void OnChoiceKeyDown(object? sender, KeyEventArgs e)
    {
        // Left and Right move to the next tile in the group, Up and Down a row; they stop at the group's ends.
        int step = e.Key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -PerRow,
            Key.Down => PerRow,
            _ => 0,
        };
        if (step == 0 || e.Source is not Control source)
            return;
        Button? tile = source as Button ?? source.FindAncestorOfType<Button>();
        if (tile == null || tile.Parent is not WrapPanel list)
            return;
        int index = list.Children.IndexOf(tile) + step;
        if (index >= 0 && index < list.Children.Count)
            list.Children[index].Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    // One theme as a tile: a tiny picture of the app in that theme (side panel, two text lines, an accent bar) with the
    // theme's name under it. The picture's colours come from that theme's palette on purpose, not from the theme in
    // use: it is a preview of the theme (a written exception to "colours from the theme", guide section 9).
    private sealed class ThemeTile
    {
        public const double Width = 124;

        public const double Height = 86;

        public ThemeTile(ThemeChoices owner, ThemeDefinition theme)
        {
            Id = theme.Id;
            Palette p = theme.Palette;
            Grid picture = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*"), Height = 48 };
            Border side = new Border { Background = Brush(p.SidePanel, p.Panel), CornerRadius = new CornerRadius(4, 0, 0, 4) };
            picture.Children.Add(side);
            StackPanel lines = new StackPanel { Spacing = 5, Margin = new Thickness(8, 9, 8, 0) };
            lines.Children.Add(new Border { Height = 4, Width = 52, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = Brush(p.Text, p.Text) });
            lines.Children.Add(new Border { Height = 4, Width = 38, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = Brush(p.TextSecondary, p.Text) });
            lines.Children.Add(new Border { Height = 6, Width = 26, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3), Background = Brush(p.Accent, p.Accent), Margin = new Thickness(0, 3, 0, 0) });
            Grid.SetColumn(lines, 1);
            picture.Children.Add(lines);
            Border screen = new Border
            {
                Child = picture,
                Background = Brush(p.Window, p.Window),
                BorderBrush = Brush(p.Line, p.Line),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                ClipToBounds = true,
            };
            TextBlock name = new TextBlock { Text = theme.DisplayName, FontSize = 11, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center };
            StackPanel content = new StackPanel { Spacing = 5 };
            content.Children.Add(screen);
            content.Children.Add(name);
            Button = new Button { Content = content, Name = "Theme_" + theme.Id, Width = Width, Height = Height, MinWidth = 0 };
            Button.Classes.Add("theme-tile");
            ToolTip.SetTip(Button, theme.DisplayName);
            AutomationProperties.SetName(Button, theme.DisplayName);
            Button.Click += (_, _) => owner.ChooseTheme(theme.Id);
        }

        public string Id { get; }

        public Button Button { get; }

        // A palette colour as a brush; an empty colour falls back to another colour of the same theme.
        private static global::Avalonia.Media.IBrush Brush(string colour, string fallback)
        {
            string c = string.IsNullOrEmpty(colour) ? fallback : colour;
            return new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.Parse(string.IsNullOrEmpty(c) ? "#808080" : c));
        }
    }
}

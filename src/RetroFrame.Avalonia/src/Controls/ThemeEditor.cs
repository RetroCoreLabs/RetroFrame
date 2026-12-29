//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The user's own themes in Settings, Appearance: make one, change its colours live with the contrast check, rename
/// and delete it (UI style guide section 17).
/// </summary>
/// <remarks>
/// It shows only when the app has called <see cref="ThemeManager.LoadUserThemes"/>. Picking a theme to change puts it
/// in use, so every change shows at once in the whole app. Changes save themselves, like the theme choice.
/// </remarks>
public sealed class ThemeEditor : UserControl
{
    private readonly ComboBox _pick;

    // The New theme button, focused when the picker's "+ New theme" tile is clicked.
    private readonly Button _new;
    private readonly ComboBox _from;
    private readonly Button _rename;
    private readonly Button _delete;
    private readonly Grid _colours;
    private readonly StackPanel _problems;
    private readonly List<string> _ids = new List<string>();
    private readonly List<string> _fromIds = new List<string>();
    private readonly Dictionary<string, (TextBox Box, Border Swatch)> _rows = new Dictionary<string, (TextBox, Border)>();
    private bool _filling;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeEditor"/> class.
    /// </summary>
    public ThemeEditor()
    {
        TextBlock title = new TextBlock { Text = "Your own themes", FontWeight = FontWeight.SemiBold };

        // No fixed width: a list box is as wide as the card allows, up to 240 (Fit). A MinWidth of
        // 180 ran past the card in a narrow settings page (RetroTerm at 640 by 420, card 139 wide).
        _pick = new ComboBox { Name = "ThemeEditorPick", HorizontalAlignment = HorizontalAlignment.Stretch, PlaceholderText = "None yet" };
        AutomationProperties.SetName(_pick, "Theme to change");
        _pick.SelectionChanged += (_, _) => OnPicked();
        _rename = new Button { Content = "Rename...", Name = "ThemeEditorRename" };
        _rename.Click += async (_, _) => await RenameAsync();
        _delete = new Button { Content = "Delete", Name = "ThemeEditorDelete" };
        _delete.Click += async (_, _) => await DeleteAsync();
        WrapPanel mineButtons = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        mineButtons.Children.Add(_rename);
        mineButtons.Children.Add(_delete);
        StackPanel mine = new StackPanel { Spacing = 8 };
        mine.Children.Add(Fit(_pick));
        mine.Children.Add(mineButtons);

        TextBlock fromLabel = new TextBlock { Text = "Start from", VerticalAlignment = VerticalAlignment.Center };
        _from = new ComboBox { Name = "ThemeEditorFrom", HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(_from, "Start a new theme from");
        Button create = new Button { Content = "New theme...", Name = "ThemeEditorNew" };
        _new = create;
        create.Click += async (_, _) => await CreateAsync();
        StackPanel make = new StackPanel { Spacing = 8 };
        make.Children.Add(fromLabel);
        make.Children.Add(Fit(_from));
        make.Children.Add(create);

        // One row per colour: the name, then its swatch and box, which go under the name when the
        // card is too narrow for all three on one line (a fixed three-column grid ran past it).
        _colours = new Grid { RowSpacing = 4, Name = "ThemeEditorColours" };
        IReadOnlyList<string> roles = ThemeManager.ColourRoles;
        for (int i = 0; i < roles.Count; i++)
        {
            _colours.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            string role = roles[i];
            TextBlock label = new TextBlock { Text = Words(role), Width = 120, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Border swatch = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1) };
            swatch.Classes.Add("theme-swatch");
            TextBox box = new TextBox { Width = 96, Name = "Colour_" + role, FontFamily = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, Liberation Mono, Noto Sans Mono, Adwaita Mono, Ubuntu Mono, monospace") };
            if (ThemeManager.MayBeEmpty(role))
                box.PlaceholderText = "Not set";
            AutomationProperties.SetName(box, Words(role));
            box.LostFocus += (_, _) => Commit(role);
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    Commit(role);
                    e.Handled = true;
                }
            };
            swatch.VerticalAlignment = VerticalAlignment.Center;
            WrapPanel row = new WrapPanel { ItemSpacing = 8, LineSpacing = 4 };
            row.Children.Add(label);
            row.Children.Add(swatch);
            row.Children.Add(box);
            Grid.SetRow(row, i);
            _colours.Children.Add(row);
            _rows[role] = (box, swatch);
        }

        _problems = new StackPanel { Spacing = 2, Name = "ThemeEditorProblems" };

        StackPanel body = new StackPanel { Spacing = 10 };
        body.Children.Add(title);
        body.Children.Add(make);
        body.Children.Add(mine);
        body.Children.Add(_colours);
        body.Children.Add(_problems);
        Content = body;
    }

    /// <summary>
    /// Gets or sets what picking a theme to change does, for an app that runs its own named command; null puts it in
    /// use directly.
    /// </summary>
    public ThemeChoices.ThemePicked? PickTheme { get; set; }

    /// <summary>
    /// Gets the theme being changed now; null when none.
    /// </summary>
    public string? EditingId => _pick.SelectedIndex >= 0 && _pick.SelectedIndex < _ids.Count ? _ids[_pick.SelectedIndex] : null;

    /// <summary>
    /// Puts the focus on the New theme button, so the user can make a theme straight away.
    /// </summary>
    public void FocusNew()
    {
        _new.Focus();
    }

    /// <summary>
    /// Picks a user theme to change (for an app's MCP server and tests).
    /// </summary>
    /// <param name="themeId">
    /// A user theme.
    /// </param>
    /// <returns>
    /// True when there was such a theme.
    /// </returns>
    public bool Edit(string themeId)
    {
        int at = _ids.IndexOf(themeId);
        if (at < 0)
            return false;

        // Already picked (a new theme is picked while the list fills): it is still put in use.
        if (_pick.SelectedIndex == at)
            OnPicked();
        else
            _pick.SelectedIndex = at;
        return true;
    }

    // A list box as wide as the card allows, never wider than 240: a grid whose first column takes
    // all the room up to that cap and whose second takes what is left over.
    private static Grid Fit(ComboBox box)
    {
        Grid grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1000, GridUnitType.Star)) { MaxWidth = 240 });
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        grid.Children.Add(box);
        return grid;
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.UserThemeChanged -= OnUserThemeChanged;
        ThemeManager.Instance.UserThemeChanged += OnUserThemeChanged;
        IsVisible = ThemeManager.Instance.ThemesFolder != null;
        FillLists(EditingId);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.UserThemeChanged -= OnUserThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    // "TextSecondary" reads "Text secondary"; "Items.Blue" reads "Item blue".
    private static string Words(string role)
    {
        string name = role.StartsWith("Items.", StringComparison.Ordinal) ? "Item" + role.Substring(6) : role;
        StringBuilder sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (i > 0 && char.IsUpper(c))
            {
                sb.Append(' ');
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private void OnUserThemeChanged(string themeId, UserThemeChange change)
    {
        FillLists(change == UserThemeChange.Deleted ? null : (themeId.Length != 0 ? themeId : EditingId));
    }

    // Both lists from the theme manager as it is now, keeping or picking the theme to change.
    private void FillLists(string? keep)
    {
        _filling = true;
        try
        {
            ThemeManager tm = ThemeManager.Instance;
            _ids.Clear();
            _fromIds.Clear();
            List<string> mine = new List<string>();
            List<string> from = new List<string> { "Nothing (a light theme)", "Nothing (a dark theme)" };
            _fromIds.Add(string.Empty);
            _fromIds.Add(string.Empty);
            int active = 0;
            IReadOnlyList<ThemeDefinition> themes = tm.Themes;
            for (int i = 0; i < themes.Count; i++)
            {
                if (tm.IsUserTheme(themes[i].Id))
                {
                    _ids.Add(themes[i].Id);
                    mine.Add(themes[i].DisplayName);
                }

                if (themes[i].Id == tm.ActiveThemeId)
                    active = from.Count;
                from.Add("A copy of " + themes[i].DisplayName);
                _fromIds.Add(themes[i].Id);
            }

            _pick.ItemsSource = mine;
            _from.ItemsSource = from;
            _from.SelectedIndex = active;
            _pick.SelectedIndex = keep != null ? _ids.IndexOf(keep) : -1;
        }
        finally
        {
            _filling = false;
        }

        ShowTheme();
    }

    private void OnPicked()
    {
        if (_filling)
            return;
        string? id = EditingId;
        if (id != null)
        {
            // Put in use, so every change shows at once.
            if (PickTheme != null)
                PickTheme(id);
            else
                ThemeManager.Instance.Apply(id);
        }

        ShowTheme();
    }

    // The colours of the theme being changed, and what the contrast check finds.
    private void ShowTheme()
    {
        string? id = EditingId;
        _rename.IsEnabled = id != null;
        _delete.IsEnabled = id != null;
        _colours.IsVisible = id != null;
        if (id == null)
        {
            _problems.Children.Clear();
            return;
        }

        IReadOnlyList<string> roles = ThemeManager.ColourRoles;
        for (int i = 0; i < roles.Count; i++)
        {
            (TextBox box, Border swatch) = _rows[roles[i]];
            string value = ThemeManager.Instance.GetColour(id, roles[i]);
            box.Text = value;
            box.Classes.Set("error", false);
            ToolTip.SetTip(box, null);
            ShowSwatch(swatch, value);
        }

        ShowProblems(id);
    }

    private void ShowProblems(string id)
    {
        _problems.Children.Clear();
        List<string> found = Contrast.Problems(ThemeManager.Instance.Find(id)!.Palette);
        if (found.Count == 0)
        {
            TextBlock ok = new TextBlock { Text = "All text reads: contrast 4.5 or more everywhere.", TextWrapping = TextWrapping.Wrap };
            ok.Classes.Add("secondary");
            _problems.Children.Add(ok);
            return;
        }

        TextBlock head = new TextBlock { Text = "Hard to read (contrast below 4.5):", TextWrapping = TextWrapping.Wrap };
        head.Classes.Add("warning-text");
        _problems.Children.Add(head);
        for (int i = 0; i < found.Count; i++)
            _problems.Children.Add(new TextBlock { Text = found[i], TextWrapping = TextWrapping.Wrap });
    }

    // A typed colour: saved and shown at once when it is a colour, marked when it is not.
    private void Commit(string role)
    {
        string? id = EditingId;
        if (id == null)
            return;
        (TextBox box, Border swatch) = _rows[role];
        string text = (box.Text ?? string.Empty).Trim();
        if (text == ThemeManager.Instance.GetColour(id, role))
            return;
        if (!(text.Length == 0 && ThemeManager.MayBeEmpty(role)) && !Color.TryParse(text, out _))
        {
            box.Classes.Set("error", true);
            ToolTip.SetTip(box, "Not a colour; write it like #1E1E1E.");
            return;
        }

        box.Classes.Set("error", false);
        ToolTip.SetTip(box, null);
        ThemeManager.Instance.SetUserColour(id, role, text);
        ShowSwatch(swatch, text);
        ShowProblems(id);
    }

    // An empty colour ("Not set") shows no swatch.
    private static void ShowSwatch(Border swatch, string value)
    {
        bool colour = Color.TryParse(value, out Color c);
        swatch.Background = colour ? new SolidColorBrush(c) : null;
        swatch.Opacity = colour ? 1 : 0;
    }

    private Window? Owner() => TopLevel.GetTopLevel(this) as Window;

    private async Task CreateAsync()
    {
        Window? owner = Owner();
        if (owner == null)
            return;
        string? name = await Dialogs.AskTextAsync(owner, new DialogRequest
        {
            AppName = owner.Title ?? string.Empty,
            Heading = "Name the new theme",
            Text = "It is saved as a file of its own in the Themes folder.",
            Buttons = new[] { "Create" },
        });
        if (name == null)
            return;
        int from = _from.SelectedIndex;
        string? copy = from >= 2 ? _fromIds[from] : null;
        try
        {
            string id = ThemeManager.Instance.CreateUserTheme(name, copy, dark: from == 1);
            Edit(id);
        }
        catch (ArgumentException e)
        {
            await Dialogs.ShowErrorAsync(owner, owner.Title ?? string.Empty, "The theme was not made.", e.Message);
        }
    }

    private async Task RenameAsync()
    {
        Window? owner = Owner();
        string? id = EditingId;
        if (owner == null || id == null)
            return;
        string old = ThemeManager.Instance.Find(id)!.DisplayName;
        string? name = await Dialogs.AskTextAsync(owner, new DialogRequest
        {
            AppName = owner.Title ?? string.Empty,
            Heading = "Rename " + old,
            Input = old,
            Buttons = new[] { "Rename" },
        });
        if (name == null || name == old)
            return;
        try
        {
            ThemeManager.Instance.RenameUserTheme(id, name);
        }
        catch (ArgumentException e)
        {
            await Dialogs.ShowErrorAsync(owner, owner.Title ?? string.Empty, "The theme was not renamed.", e.Message);
        }
    }

    private async Task DeleteAsync()
    {
        Window? owner = Owner();
        string? id = EditingId;
        if (owner == null || id == null)
            return;
        string name = ThemeManager.Instance.Find(id)!.DisplayName;
        bool sure = await Dialogs.ConfirmAsync(owner, new DialogRequest
        {
            AppName = owner.Title ?? string.Empty,
            Kind = DialogKind.Delete,
            Heading = "Delete the theme " + name + "?",
            Text = "Its file is deleted. If it is in use, the built-in theme takes its place.",
            Buttons = new[] { "Delete" },
        });
        if (sure)
            ThemeManager.Instance.DeleteUserTheme(id);
    }
}

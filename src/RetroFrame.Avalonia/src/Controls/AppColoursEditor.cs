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
using Avalonia.Media;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The user's own set of an app's colours (RetroSchematic's drawing colours) in Settings, Appearance (UI style guide
/// section 18, Ronny 2026-12-06): one set for light themes, one for dark and one for high contrast.
/// </summary>
/// <remarks>
/// <para><b>What it draws</b></para>
///  - A heading with the app's name, then a choice of the kind of theme: Light themes, Dark themes, High contrast. It
///    starts on the kind in use.
///  - A row per colour: its name, a #RRGGBB box and a swatch. A change is saved at once as the user's own set for that
///    kind (<see cref="ThemeManager.SetUserAppColours"/>) and shows at once while that kind is in use.
///  - "Use the standard colours" removes the user's set for that kind (<see cref="ThemeManager.ClearUserAppColours"/>).
/// It shows only while an app has registered colours and the themes folder is known (where the set is saved).
/// </remarks>
public sealed class AppColoursEditor : UserControl
{
    private static readonly AppColourKind[] s_kinds = new AppColourKind[] { AppColourKind.Light, AppColourKind.Dark, AppColourKind.HighContrast };

    private readonly TextBlock _title;
    private readonly ComboBox _kind;
    private readonly Grid _rows;
    private readonly Button _reset;
    private readonly TextBlock _note;
    private readonly Dictionary<string, (TextBox Box, Border Swatch)> _boxes = new Dictionary<string, (TextBox, Border)>();
    private string? _app;
    private bool _filling;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppColoursEditor"/> class.
    /// </summary>
    public AppColoursEditor()
    {
        _title = new TextBlock { FontWeight = FontWeight.SemiBold, Name = "AppColoursTitle" };
        _kind = new ComboBox { Name = "AppColoursKind", MinWidth = 160 };
        _kind.Items.Add("Light themes");
        _kind.Items.Add("Dark themes");
        _kind.Items.Add("High contrast");
        AutomationProperties.SetName(_kind, "Kind of theme");
        _kind.SelectionChanged += (_, _) =>
        {
            if (!_filling)
                ShowSet();
        };
        _reset = new Button { Content = "Use the standard colours", Name = "AppColoursReset" };
        _reset.Click += (_, _) =>
        {
            if (_app != null)
                ThemeManager.Instance.ClearUserAppColours(_app, Kind);
        };
        WrapPanel top = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        top.Children.Add(_kind);
        top.Children.Add(_reset);
        _note = new TextBlock { TextWrapping = TextWrapping.Wrap, Name = "AppColoursNote" };
        _note.Classes.Add("muted");
        _rows = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"), Name = "AppColoursRows" };
        StackPanel all = new StackPanel { Spacing = 8, Margin = new Thickness(0, 16, 0, 0) };
        all.Children.Add(_title);
        all.Children.Add(top);
        all.Children.Add(_note);
        all.Children.Add(_rows);
        Content = all;
        IsVisible = false;
        Refresh();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Listens only while on screen, so a closed Settings tab is not kept alive by the theme manager.
        ThemeManager.Instance.AppColoursChanged += Refresh;
        ThemeManager.Instance.Applied += OnApplied;
        Refresh();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.AppColoursChanged -= Refresh;
        ThemeManager.Instance.Applied -= OnApplied;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnApplied(string themeId) => Refresh();

    // The kind chosen in the list.
    private AppColourKind Kind => _kind.SelectedIndex >= 0 && _kind.SelectedIndex < s_kinds.Length ? s_kinds[_kind.SelectedIndex] : AppColourKind.Light;

    /// <summary>
    /// Shows the first app that registered colours, or hides itself when there is none or no themes folder yet.
    /// </summary>
    public void Refresh()
    {
        ThemeManager themes = ThemeManager.Instance;
        IReadOnlyList<string> apps = themes.AppColourApps;
        if (apps.Count == 0 || themes.ThemesFolder == null)
        {
            IsVisible = false;
            return;
        }

        string app = apps[0];
        bool fresh = app != _app;
        _app = app;
        IsVisible = true;
        _title.Text = app + " colours";
        if (fresh)
        {
            BuildRows(themes.AppColourRoles(app));
            _filling = true;
            _kind.SelectedIndex = System.Array.IndexOf(s_kinds, themes.ActiveKind);
            _filling = false;
        }

        ShowSet();
    }

    private void BuildRows(IReadOnlyList<string> roles)
    {
        _rows.Children.Clear();
        _rows.RowDefinitions.Clear();
        _boxes.Clear();
        for (int i = 0; i < roles.Count; i++)
        {
            string role = roles[i];
            _rows.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            TextBlock label = new TextBlock { Text = role, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 12, 2) };
            Border swatch = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 8, 0) };
            swatch.Classes.Add("theme-swatch");
            TextBox box = new TextBox { Width = 96, Name = "AppColour_" + role };

            // The shared monospace setting (section 10), never a font list typed here.
            box.Classes.Add("mono");
            AutomationProperties.SetName(box, role);
            box.LostFocus += (_, _) => Commit(role);
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    Commit(role);
                    e.Handled = true;
                }
            };
            Grid.SetRow(label, i);
            Grid.SetRow(swatch, i);
            Grid.SetColumn(swatch, 1);
            Grid.SetRow(box, i);
            Grid.SetColumn(box, 2);
            _rows.Children.Add(label);
            _rows.Children.Add(swatch);
            _rows.Children.Add(box);
            _boxes[role] = (box, swatch);
        }
    }

    // Fills the boxes with the set in use for the chosen kind: the user's own, or the standard one.
    private void ShowSet()
    {
        if (_app == null)
            return;
        ThemeManager themes = ThemeManager.Instance;
        AppColourKind kind = Kind;
        IReadOnlyDictionary<string, Color> colours = themes.AppColours(_app, kind);
        bool own = themes.HasUserAppColours(_app, kind);
        _reset.IsEnabled = own;
        _note.Text = own
            ? "Your own colours, used by every theme of this kind."
            : "The standard colours. Change one to make your own set for every theme of this kind.";
        foreach (KeyValuePair<string, (TextBox Box, Border Swatch)> row in _boxes)
        {
            if (!colours.TryGetValue(row.Key, out Color c))
                continue;
            row.Value.Box.Text = Hex(c);
            row.Value.Box.Classes.Set("error", false);
            row.Value.Swatch.Background = new SolidColorBrush(c);
        }
    }

    private void Commit(string role)
    {
        if (_app == null)
            return;
        (TextBox box, Border swatch) = _boxes[role];
        string text = (box.Text ?? string.Empty).Trim();
        if (!Color.TryParse(text, out Color colour))
        {
            box.Classes.Set("error", true);
            ToolTip.SetTip(box, "Not a colour; write it like #1E1E1E.");
            return;
        }

        box.Classes.Set("error", false);
        ToolTip.SetTip(box, null);
        IReadOnlyDictionary<string, Color> now = ThemeManager.Instance.AppColours(_app, Kind);
        if (now.TryGetValue(role, out Color was) && was == colour)
            return;
        swatch.Background = new SolidColorBrush(colour);
        ThemeManager.Instance.SetUserAppColours(_app, Kind, new Dictionary<string, Color> { [role] = colour });
    }

    private static string Hex(Color c) => "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
}

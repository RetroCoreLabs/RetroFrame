//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// Holds every theme, applies the one the user picked, and re-colours the whole app at once.
/// </summary>
/// <remarks>
/// <para><b>How it works</b></para>
/// Each theme's brushes are put in the application's theme dictionaries under the theme's variant. Picking a theme
/// sets the application's requested variant, so every <c>DynamicResource</c> picks up the new brushes at once.
/// The user chooses a mode (light, dark or Follow Windows) and one theme for each of the two columns, light and
/// dark (the theme picker in section 9). Follow Windows uses the light column while Windows is light and the dark
/// column while it is dark, and switches when Windows does.
/// <para><b>Rules from the UI style guide (section 4 and 9)</b></para>
/// The theme applies at once and saves itself, from anywhere: it is not part of a settings tab's Save/Cancel.
/// "Follow Windows" is the first-run choice. Every theme publishes every key in <see cref="ThemeKeys"/>.
/// <para><b>Where the catalogue came from</b></para>
/// The eight themes below are the ones RetroAdmin, RetroCommander and RetroTerm already offered, with their ids
/// kept so a saved choice still works. Retro Dark is new: the reference dark palette in the style guide.
/// </remarks>
public sealed partial class ThemeManager
{
    /// <summary>
    /// The id of the "Follow Windows" choice, which is not a theme of its own.
    /// </summary>
    public const string FollowWindowsId = "FollowWindows";

    /// <summary>
    /// The light theme chosen when nothing is saved yet.
    /// </summary>
    public const string DefaultLightThemeId = "Light";

    /// <summary>
    /// The dark theme chosen when nothing is saved yet: the guide's reference dark palette.
    /// </summary>
    public const string DefaultDarkThemeId = "RetroDark";

    // The fourth part of the saved line while coloured icons are off.
    private const string PlainIcons = "PlainIcons";

    // Marks the folded groups in the saved line: "Folded=Retro|Modern".
    private const string FoldedMark = "Folded=";

    // Marks card tabs in the saved line; two-line tabs, the default, write nothing.
    private const string CardTabs = "CardTabs";

    // The picker's groups the user has folded.
    private readonly System.Collections.Generic.List<string> _folded = new System.Collections.Generic.List<string>();

    private readonly List<ThemeDefinition> _themes = new List<ThemeDefinition>();
    private Application? _app;
    private ThemeSaver? _save;

    private ThemeManager()
    {
        BuildThemes();
    }

    /// <summary>
    /// Called to save the user's theme choice; the app decides where it is kept.
    /// </summary>
    /// <param name="choice">
    /// The whole choice in one line, as <see cref="SavedChoice"/> writes it: mode, light theme and dark theme,
    /// for example <c>FollowWindows;Light;RetroDark</c>. Give it back unchanged to <see cref="Initialize"/>.
    /// </param>
    public delegate void ThemeSaver(string choice);

    /// <summary>
    /// Called after the theme in use, the mode or a column's choice has changed.
    /// </summary>
    /// <param name="themeId">
    /// The id of the theme now in use (never <see cref="FollowWindowsId"/>).
    /// </param>
    public delegate void ThemeApplied(string themeId);

    /// <summary>
    /// Raised after any change to the choice, so a theme picker can show it.
    /// </summary>
    public event ThemeApplied? Applied;

    /// <summary>
    /// Gets the one theme manager of the app.
    /// </summary>
    public static ThemeManager Instance { get; } = new ThemeManager();

    /// <summary>
    /// Gets every theme, light ones first, in the order the picker lists them.
    /// </summary>
    public IReadOnlyList<ThemeDefinition> Themes => _themes;

    /// <summary>
    /// Gets the mode: always light, always dark, or follow the operating system (the first-run choice).
    /// </summary>
    public ThemeMode Mode { get; private set; } = ThemeMode.FollowWindows;

    /// <summary>
    /// Gets the theme used whenever the light mode is in use (the selected name in the picker's light column).
    /// </summary>
    public string LightThemeId { get; private set; } = DefaultLightThemeId;

    /// <summary>
    /// Gets the theme used whenever the dark mode is in use (the selected name in the picker's dark column).
    /// </summary>
    public string DarkThemeId { get; private set; } = DefaultDarkThemeId;

    /// <summary>
    /// Gets a value indicating whether the dark column is in use right now: the mode is dark, or it follows an
    /// operating system that is set to dark.
    /// </summary>
    public bool IsDarkInUse => Mode == ThemeMode.Dark || (Mode == ThemeMode.FollowWindows && SystemIsDark());

    /// <summary>
    /// Gets the id of the theme in use right now.
    /// </summary>
    public string ActiveThemeId => IsDarkInUse ? DarkThemeId : LightThemeId;

    /// <summary>
    /// Gets the id of the current choice as one value: <see cref="FollowWindowsId"/> while following Windows, else
    /// the theme in use.
    /// </summary>
    public string CurrentId => Mode == ThemeMode.FollowWindows ? FollowWindowsId : ActiveThemeId;

    /// <summary>
    /// Gets a value indicating whether the app follows the operating system's light or dark setting.
    /// </summary>
    public bool IsFollowingWindows => Mode == ThemeMode.FollowWindows;

    /// <summary>
    /// Gets a value indicating whether item icons are drawn in their own colour on a tinted tile (the setting
    /// "Coloured icons", on by default); off draws the same icons in the text colour with no tile.
    /// </summary>
    public bool ColouredIcons { get; private set; } = true;

    /// <summary>
    /// Gets the whole choice as the one line that is saved: mode, light theme and dark theme, and a fourth part
    /// <c>PlainIcons</c> only while coloured icons are off.
    /// </summary>
    public string SavedChoice => Mode + ";" + LightThemeId + ";" + DarkThemeId + (ColouredIcons ? string.Empty : ";" + PlainIcons)
        + (TabLook == Controls.TabLook.Card ? ";" + CardTabs : string.Empty)
        + (_folded.Count == 0 ? string.Empty : ";" + FoldedMark + string.Join("|", _folded));

    /// <summary>
    /// Gets how every app's tabs look (UI style guide section 1): two lines, the default, or card. Saved with the
    /// theme choice and offered in Settings, Appearance.
    /// </summary>
    public Controls.TabLook TabLook { get; private set; } = Controls.TabLook.TwoLines;

    /// <summary>
    /// Changes how the tabs look in every strip that follows the setting, and saves it.
    /// </summary>
    /// <param name="look">
    /// Two lines or card.
    /// </param>
    /// <param name="persist">
    /// False in a test, so the user's real settings are not written.
    /// </param>
    public void SetTabLook(Controls.TabLook look, bool persist = true)
    {
        TabLook = look;
        Refresh(persist);
    }

    /// <summary>
    /// Gets whether a group of the theme picker is folded; the choice is saved with the theme choice.
    /// </summary>
    /// <param name="group">
    /// The group, one of <see cref="ThemeGroups.All"/>.
    /// </param>
    /// <returns>
    /// True when folded.
    /// </returns>
    public bool IsGroupFolded(string group)
    {
        return _folded.Contains(group);
    }

    /// <summary>
    /// Folds or opens a group of the theme picker, and saves it.
    /// </summary>
    /// <param name="group">
    /// The group.
    /// </param>
    /// <param name="folded">
    /// True to fold it.
    /// </param>
    /// <param name="persist">
    /// False in a test, so the user's real settings are not written.
    /// </param>
    public void SetGroupFolded(string group, bool folded, bool persist = true)
    {
        bool now = _folded.Contains(group);
        if (now == folded)
            return;
        if (folded)
            _folded.Add(group);
        else
            _folded.Remove(group);
        if (persist)
            _save?.Invoke(SavedChoice);
    }

    /// <summary>
    /// Puts every theme's brushes into the app and applies the saved choice.
    /// </summary>
    /// <param name="app">
    /// The running application. Call once, before the first window is shown.
    /// </param>
    /// <param name="saved">
    /// The line saved last time (see <see cref="SavedChoice"/>), or null for the first run, which follows Windows.
    /// A single theme id saved by an older version is also understood: that theme, in its own mode.
    /// </param>
    /// <param name="save">
    /// Called to save a new choice; null saves nothing.
    /// </param>
    public void Initialize(Application app, string? saved, ThemeSaver? save)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Called again (once with no saved choice before a missing home folder is settled, then with the real one): the
        // first call's handler goes, so a Windows light/dark switch refreshes once, not once per call (RetroCommander
        // found the double refresh, 2026-12-04).
        if (_app?.PlatformSettings != null)
            _app.PlatformSettings.ColorValuesChanged -= OnSystemColoursChanged;
        _app = app;
        _save = save;
        for (int i = 0; i < _themes.Count; i++)
        {
            ThemeDefinition def = _themes[i];
            app.Resources.ThemeDictionaries[def.Variant] = BuildBrushDictionary(def.Palette);
        }

        Mode = ThemeMode.FollowWindows;
        LightThemeId = DefaultLightThemeId;
        DarkThemeId = DefaultDarkThemeId;
        ColouredIcons = true;
        Load(saved);

        // Follow Windows: when the operating system switches between light and dark, switch columns with it.
        if (app.PlatformSettings != null)
            app.PlatformSettings.ColorValuesChanged += OnSystemColoursChanged;

        Refresh(persist: false);
    }

    /// <summary>
    /// Sets the mode at once: always light, always dark, or follow Windows.
    /// </summary>
    /// <param name="mode">
    /// The new mode.
    /// </param>
    /// <param name="persist">
    /// True to save the choice; tests pass false so they never change a saved choice.
    /// </param>
    public void SetMode(ThemeMode mode, bool persist = true)
    {
        Mode = mode;
        Refresh(persist);
    }

    /// <summary>
    /// Switches coloured item icons on or off at once, in every open window.
    /// </summary>
    /// <param name="coloured">
    /// True for icons in their own colour on a tinted tile; false for the text colour and no tile.
    /// </param>
    /// <param name="persist">
    /// True to save the choice; tests pass false so they never change a saved choice.
    /// </param>
    public void SetColouredIcons(bool coloured, bool persist = true)
    {
        ColouredIcons = coloured;
        Refresh(persist);
    }

    /// <summary>
    /// Chooses a theme for its own column (light or dark) and shows it at once.
    /// </summary>
    /// <remarks>
    /// The theme becomes its column's choice and the mode becomes that column, so a click always shows the theme
    /// picked. Follow Windows ends there too, until it is chosen again (Ronny, 2026-12-29). Until then that mode
    /// stayed: a dark theme picked while Windows was light was only kept for later, and nothing changed on screen.
    /// To put back a whole earlier choice, set both themes first and the mode last.
    /// </remarks>
    /// <param name="themeId">
    /// A theme id from <see cref="Themes"/>. An unknown id changes nothing.
    /// </param>
    /// <param name="persist">
    /// True to save the choice; tests pass false so they never change a saved choice.
    /// </param>
    /// <returns>
    /// True when the theme was found.
    /// </returns>
    public bool SetTheme(string themeId, bool persist = true)
    {
        ThemeDefinition? theme = Find(themeId);
        if (theme == null)
            return false;

        if (theme.IsLight)
            LightThemeId = theme.Id;
        else
            DarkThemeId = theme.Id;
        Mode = theme.IsLight ? ThemeMode.Light : ThemeMode.Dark;
        Refresh(persist);
        return true;
    }

    /// <summary>
    /// Applies one choice at once: <see cref="FollowWindowsId"/> sets the Follow Windows mode; a theme id makes
    /// that theme its column's choice and sets the mode to that column.
    /// </summary>
    /// <param name="themeId">
    /// A theme id from <see cref="Themes"/>, or <see cref="FollowWindowsId"/>. An unknown id changes nothing.
    /// </param>
    /// <param name="persist">
    /// True to save the choice for the next start; tests pass false so they never change a saved choice.
    /// </param>
    /// <returns>
    /// True when the choice was applied; false for an unknown id or before <see cref="Initialize"/>.
    /// </returns>
    public bool Apply(string themeId, bool persist = true)
    {
        if (_app == null)
            return false;

        if (themeId == FollowWindowsId)
        {
            SetMode(ThemeMode.FollowWindows, persist);
            return true;
        }

        ThemeDefinition? theme = Find(themeId);
        if (theme == null)
            return false;
        if (theme.IsLight)
            LightThemeId = theme.Id;
        else
            DarkThemeId = theme.Id;
        Mode = theme.IsLight ? ThemeMode.Light : ThemeMode.Dark;
        Refresh(persist);
        return true;
    }

    // Reads a saved line: "mode;light;dark", or a single theme id from before the two columns existed.
    private void Load(string? saved)
    {
        // Everything after the three fixed parts starts at its default, so a line without them (the first run, or a
        // line from before they existed) never keeps what an earlier line set.
        ColouredIcons = true;
        TabLook = Controls.TabLook.TwoLines;
        _folded.Clear();
        if (string.IsNullOrWhiteSpace(saved) || saved == FollowWindowsId)
            return;

        string[] parts = saved.Split(';');
        if (parts.Length >= 3 && parts.Length <= 6)
        {
            // After the three fixed parts, each optional, in this order: PlainIcons, CardTabs, Folded=group|group.
            // An older RetroFrame (before 2026-12-04) takes three or four parts only: it reads a fourth CardTabs as
            // coloured icons on, and drops a line of five or six parts entirely, going back to Follow Windows and the
            // default themes. Nothing breaks, but that older build loses the saved choice.
            for (int p = 3; p < parts.Length; p++)
            {
                if (parts[p] == PlainIcons)
                    ColouredIcons = false;
                else if (parts[p] == CardTabs)
                    TabLook = Controls.TabLook.Card;
                else if (parts[p].StartsWith(FoldedMark, StringComparison.Ordinal))
                    _folded.AddRange(parts[p].Substring(FoldedMark.Length).Split('|', StringSplitOptions.RemoveEmptyEntries));
            }

            if (Enum.TryParse(parts[0], out ThemeMode mode))
                Mode = mode;
            ThemeDefinition? light = Find(parts[1]);
            if (light != null && light.IsLight)
                LightThemeId = light.Id;
            ThemeDefinition? dark = Find(parts[2]);
            if (dark != null && !dark.IsLight)
                DarkThemeId = dark.Id;
            return;
        }

        ThemeDefinition? old = Find(saved);
        if (old == null)
            return;
        if (old.IsLight)
            LightThemeId = old.Id;
        else
            DarkThemeId = old.Id;
        Mode = old.IsLight ? ThemeMode.Light : ThemeMode.Dark;
    }

    // Puts the theme in use on screen, saves the choice when asked, and tells the pickers.
    private void Refresh(bool persist)
    {
        if (_app == null)
            return;

        ThemeDefinition? theme = Find(ActiveThemeId);
        if (theme == null)
            return;
        _app.RequestedThemeVariant = theme.Variant;
        ApplyAppColours();
        if (persist)
            _save?.Invoke(SavedChoice);
        Applied?.Invoke(theme.Id);
    }

    private bool SystemIsDark()
    {
        // No platform settings (for example in headless tests): treated as light, the first-run look of Windows.
        PlatformColorValues? values = _app?.PlatformSettings?.GetColorValues();
        return values != null && values.ThemeVariant == PlatformThemeVariant.Dark;
    }

    private void OnSystemColoursChanged(object? sender, PlatformColorValues e)
    {
        if (Mode == ThemeMode.FollowWindows)
            Refresh(persist: false);
    }

    /// <summary>
    /// Finds a theme by its id, ignoring capitals.
    /// </summary>
    /// <param name="themeId">
    /// The id to look for.
    /// </param>
    /// <returns>
    /// The theme, or null when there is none with that id.
    /// </returns>
    public ThemeDefinition? Find(string themeId)
    {
        for (int i = 0; i < _themes.Count; i++)
        {
            if (string.Equals(_themes[i].Id, themeId, StringComparison.OrdinalIgnoreCase))
                return _themes[i];
        }

        return null;
    }

    /// <summary>
    /// Builds the brushes for one theme: every key in <see cref="ThemeKeys"/>, plus the colours Avalonia's own
    /// controls take their accent and focus ring from.
    /// </summary>
    /// <param name="p">
    /// The theme's colours.
    /// </param>
    /// <returns>
    /// The brush dictionary for the theme.
    /// </returns>
    public static ResourceDictionary BuildBrushDictionary(Palette p)
    {
        ResourceDictionary rd = new ResourceDictionary();
        Color accent = Color.Parse(p.Accent);
        Color fault = Color.Parse(p.Fault);

        Add(rd, ThemeKeys.Window, p.Window);
        Add(rd, ThemeKeys.Panel, p.Panel);
        Add(rd, ThemeKeys.Raised, p.Raised);
        Add(rd, ThemeKeys.Line, p.Line);
        Add(rd, ThemeKeys.LineStrong, p.LineStrong);
        Add(rd, ThemeKeys.Accent, p.Accent);
        rd[ThemeKeys.AccentHover] = new SolidColorBrush(Shade(accent, 0.85));
        rd[ThemeKeys.AccentPressed] = new SolidColorBrush(Shade(accent, 0.70));
        rd[ThemeKeys.OnAccent] = new SolidColorBrush(Contrast.TextOn(accent));
        Add(rd, ThemeKeys.Text, p.Text);
        Add(rd, ThemeKeys.TextSecondary, p.TextSecondary);
        Add(rd, ThemeKeys.TextMuted, p.TextMuted.Length != 0 ? p.TextMuted : p.TextSecondary);
        Add(rd, ThemeKeys.Dim, p.Dim.Length != 0 ? p.Dim : p.LineStrong);
        Add(rd, ThemeKeys.Selected, p.Selected);
        Add(rd, ThemeKeys.Hover, p.Hover);
        Add(rd, ThemeKeys.SidePanel, p.SidePanel);
        Add(rd, ThemeKeys.SidePanelLine, p.SidePanelLine);
        Add(rd, ThemeKeys.Warning, p.Warning);
        Add(rd, ThemeKeys.WarningBackground, p.WarningBackground);
        Add(rd, ThemeKeys.Success, p.Success);
        Add(rd, ThemeKeys.SuccessBackground, p.SuccessBackground);
        Add(rd, ThemeKeys.Fault, p.Fault);
        Add(rd, ThemeKeys.FaultBackground, p.FaultBackground);
        Add(rd, ThemeKeys.FaultText, p.FaultText);
        rd[ThemeKeys.OnFault] = new SolidColorBrush(Contrast.TextOn(fault));
        rd[ThemeKeys.Danger] = new SolidColorBrush(Contrast.DarkenForWhiteText(fault));
        rd[ThemeKeys.OnDanger] = new SolidColorBrush(Colors.White);
        Add(rd, ThemeKeys.Screen, p.Screen.Length != 0 ? p.Screen : "#0C0E10");

        // Item colours: the icon's colour, and the same at about 15% for the tile behind it.
        AddItem(rd, ItemColour.Blue, p.Items.Blue);
        AddItem(rd, ItemColour.Teal, p.Items.Teal);
        AddItem(rd, ItemColour.Indigo, p.Items.Indigo);
        AddItem(rd, ItemColour.Violet, p.Items.Violet);
        AddItem(rd, ItemColour.Magenta, p.Items.Magenta);
        AddItem(rd, ItemColour.Pink, p.Items.Pink);
        AddItem(rd, ItemColour.Slate, p.Items.Slate);

        // Avalonia's Fluent controls (check boxes, sliders, the selected tab, the accent button) take their accent
        // from these colours. Without them they keep Windows' own accent and ignore the theme (the trap the style
        // guide's audit found).
        rd["SystemAccentColor"] = accent;
        rd["SystemAccentColorLight1"] = Shade(accent, 1.15);
        rd["SystemAccentColorLight2"] = Shade(accent, 1.30);
        rd["SystemAccentColorLight3"] = Shade(accent, 1.45);
        rd["SystemAccentColorDark1"] = Shade(accent, 0.85);
        rd["SystemAccentColorDark2"] = Shade(accent, 0.70);
        rd["SystemAccentColorDark3"] = Shade(accent, 0.55);

        // The keyboard focus ring: accent on the outside, window colour inside, in every theme (section 9).
        rd["SystemControlFocusVisualPrimaryBrush"] = new SolidColorBrush(accent);
        rd["SystemControlFocusVisualSecondaryBrush"] = new SolidColorBrush(Color.Parse(p.Window));
        return rd;
    }

    private static void Add(ResourceDictionary rd, string key, string hex)
    {
        rd[key] = new SolidColorBrush(Color.Parse(hex));
    }

    private static void AddItem(ResourceDictionary rd, ItemColour colour, string hex)
    {
        Color c = Color.Parse(hex);
        rd[ThemeKeys.Item(colour)] = new SolidColorBrush(c);
        rd[ThemeKeys.ItemTile(colour)] = new SolidColorBrush(Color.FromArgb(0x26, c.R, c.G, c.B));
    }

    // Multiplies a colour's channels: below 1 darkens, above 1 lightens (capped at white).
    private static Color Shade(Color c, double factor)
    {
        byte r = (byte)Math.Clamp((int)(c.R * factor), 0, 255);
        byte g = (byte)Math.Clamp((int)(c.G * factor), 0, 255);
        byte b = (byte)Math.Clamp((int)(c.B * factor), 0, 255);
        return Color.FromArgb(c.A, r, g, b);
    }

    private void BuildThemes()
    {
        // ---- Light (the original Fluent palette) ----
        _themes.Add(new ThemeDefinition("Light", "Light", ThemeVariant.Light, new Palette
        {
            Window = "#F3F3F3",
            Panel = "#FFFFFF",
            Raised = "#F8F8F8",
            Line = "#D0D0D0",
            LineStrong = "#3C3C3C",
            Accent = "#006FC8",
            Text = "#202020",
            TextSecondary = "#666666",
            Selected = "#CDE8FF",
            Hover = "#EAF6FF",
            SidePanel = "#F0F0F0",
            SidePanelLine = "#E0E0E0",
            WarningBackground = "#FFF8DC",
            Warning = "#8A6100",
            SuccessBackground = "#F0F8F0",
            Success = "#2E8B3D",
            FaultBackground = "#FDE7E9",
            Fault = "#E81123",
            FaultText = "#C42B1C",
            Items = new ItemShades
            {
                Blue = "#0F62B8",
                Teal = "#006C7A",
                Indigo = "#3F4CC4",
                Violet = "#6B3FC0",
                Magenta = "#96309F",
                Pink = "#B0216F",
                Slate = "#4F5966",
            },
        }));

        // ---- Retro Dark: the reference dark palette of the UI style guide (section 9). Registered under the
        //      plain Dark variant, so "Follow Windows" uses it when the operating system is dark. ----
        _themes.Add(new ThemeDefinition("RetroDark", "Retro Dark", ThemeVariant.Dark, new Palette
        {
            Window = "#16181C",
            Panel = "#1B1E23",
            Raised = "#20242A",
            Line = "#2A2E35",
            LineStrong = "#3A3F47",
            Accent = "#5FD38D",
            Text = "#E6E8EB",
            TextSecondary = "#B8BEC7",
            TextMuted = "#9AA1AB",
            Dim = "#5C636E",
            Selected = "#262A31",
            Hover = "#262A31",
            SidePanel = "#1B1E23",
            SidePanelLine = "#2A2E35",
            WarningBackground = "#3A3020",
            Warning = "#E8B04A",
            SuccessBackground = "#1E3326",
            Success = "#5FD38D",
            FaultBackground = "#3A1F1E",
            Fault = "#E5534B",
            FaultText = "#F4A9A4",
            Screen = "#0C0E10",
        }));

        // ---- Dark (neutral dark): RetroAdmin's old default, kept under its own variant now that Retro Dark
        //      takes the plain Dark one. ----
        _themes.Add(new ThemeDefinition("Dark", "Dark", new ThemeVariant("NeutralDark", ThemeVariant.Dark), new Palette
        {
            Window = "#1E1E1E",
            Panel = "#252526",
            Raised = "#2D2D30",
            Line = "#3F3F46",
            LineStrong = "#555555",
            Accent = "#1E8EFF",
            Text = "#E8E8E8",
            TextSecondary = "#A0A0A0",
            Selected = "#094771",
            Hover = "#2A2D2E",
            SidePanel = "#252526",
            SidePanelLine = "#3F3F46",
            WarningBackground = "#3A3320",
            Warning = "#D7B600",
            SuccessBackground = "#1E3320",
            Success = "#4EC94E",
            FaultBackground = "#3A1D1D",
            Fault = "#D17272",
            FaultText = "#FF99A4",
        }));

        // ---- Solarized Dark (Ethan Schoonover's palette) ----
        _themes.Add(new ThemeDefinition("SolarizedDark", "Solarized Dark", new ThemeVariant("SolarizedDark", ThemeVariant.Dark), new Palette
        {
            Window = "#002B36",
            Panel = "#073642",
            Raised = "#08404F",
            Line = "#094B5A",
            LineStrong = "#586E75",
            Accent = "#4AA1DE",
            Text = "#B1BBBB",
            TextSecondary = "#97A9AF",
            Selected = "#0B4F60",
            Hover = "#0B4A59",
            SidePanel = "#073642",
            SidePanelLine = "#094B5A",
            WarningBackground = "#33301A",
            Warning = "#C29300",
            SuccessBackground = "#14361F",
            Success = "#859900",
            FaultBackground = "#3A1F1A",
            Fault = "#E87977",
            FaultText = "#E8857F",
        }));

        // ---- Nord (arctic palette) ----
        _themes.Add(new ThemeDefinition("Nord", "Nord", new ThemeVariant("Nord", ThemeVariant.Dark), new Palette
        {
            Window = "#2E3440",
            Panel = "#3B4252",
            Raised = "#434C5E",
            Line = "#4C566A",
            LineStrong = "#5E6877",
            Accent = "#88C0D0",
            Text = "#ECEFF4",
            TextSecondary = "#B7BFCB",
            Selected = "#434C5E",
            Hover = "#3B4252",
            SidePanel = "#3B4252",
            SidePanelLine = "#4C566A",
            WarningBackground = "#4A3F2A",
            Warning = "#EBCB8B",
            SuccessBackground = "#34402C",
            Success = "#A3BE8C",
            FaultBackground = "#43292C",
            Fault = "#D9A2A8",
            FaultText = "#D99CA3",
        }));

        // ---- Retro Green (P1 phosphor), Amber CRT (P3 phosphor) and Synthwave '84 come from RetroTerm. ----
        _themes.Add(new ThemeDefinition("RetroGreen", "Retro Green", new ThemeVariant("RetroGreen", ThemeVariant.Dark), new Palette
        {
            Window = "#001100",
            Panel = "#002200",
            Raised = "#001A00",
            Line = "#004400",
            LineStrong = "#005500",
            Accent = "#00FF00",
            Text = "#00FF00",
            TextSecondary = "#00AA00",
            Selected = "#004400",
            Hover = "#003300",
            SidePanel = "#002200",
            SidePanelLine = "#004400",
            WarningBackground = "#1A1A00",
            Warning = "#FFFF00",
            SuccessBackground = "#002200",
            Success = "#00FF00",
            FaultBackground = "#220000",
            Fault = "#FF3300",
            FaultText = "#FF6644",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("AmberCrt", "Amber CRT", new ThemeVariant("AmberCrt", ThemeVariant.Dark), new Palette
        {
            Window = "#1A0F00",
            Panel = "#261800",
            Raised = "#221400",
            Line = "#553300",
            LineStrong = "#664400",
            Accent = "#FFB000",
            Text = "#FFB000",
            TextSecondary = "#CC8800",
            Selected = "#443300",
            Hover = "#332200",
            SidePanel = "#261800",
            SidePanelLine = "#553300",
            WarningBackground = "#262600",
            Warning = "#FFFF00",
            SuccessBackground = "#261800",
            Success = "#FFB000",
            FaultBackground = "#220000",
            Fault = "#FF3300",
            FaultText = "#FF6644",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("Synthwave", "Synthwave '84", new ThemeVariant("Synthwave", ThemeVariant.Dark), new Palette
        {
            Window = "#262335",
            Panel = "#2A2139",
            Raised = "#241B2F",
            Line = "#463465",
            LineStrong = "#614D85",
            Accent = "#FF7EDB",
            Text = "#FFFFFF",
            TextSecondary = "#B893CE",
            Selected = "#463465",
            Hover = "#34294F",
            SidePanel = "#2A2139",
            SidePanelLine = "#463465",
            WarningBackground = "#332B1F",
            Warning = "#FEDE5D",
            SuccessBackground = "#12332A",
            Success = "#72F1B8",
            FaultBackground = "#351525",
            Fault = "#FE4C57",
            FaultText = "#F97E72",
        }));

        // ---- High Contrast (black, white and bright colours) ----
        // ---- Thirteen themes from the ui-style-guide theme lab (Ronny, 2026-12-04): seven retro, six modern. The lab has
        //      no hover colour, so Hover uses the raised colour (agreed with ui-style-guide). ----
        _themes.Add(new ThemeDefinition("WorkbenchBlue", "Workbench Blue", new ThemeVariant("WorkbenchBlue", ThemeVariant.Dark), new Palette
        {
            Window = "#0B4A8F",
            Panel = "#083D78",
            Raised = "#11579F",
            Line = "#2A66A8",
            LineStrong = "#4A82BE",
            Accent = "#FF8A1F",
            Text = "#FFFFFF",
            TextSecondary = "#D6E4F3",
            TextMuted = "#D5E2F0",
            Dim = "#5C83AE",
            Selected = "#1A64AD",
            SidePanel = "#083D78",
            SidePanelLine = "#2A66A8",
            WarningBackground = "#3E4A2A",
            Warning = "#FFC24A",
            SuccessBackground = "#14505A",
            Success = "#7FE08A",
            FaultBackground = "#4A2A4A",
            Fault = "#FFBEB6",
            FaultText = "#FFB3A8",
            Screen = "#062F5E",
            Hover = "#11579F",
            // Icon shades for a strong blue selection: the same set as High Contrast.
            Items = new ItemShades
            {
                Blue = "#DCEEFF",
                Teal = "#C4F6FB",
                Indigo = "#E4E7FF",
                Violet = "#EFE4FF",
                Magenta = "#FBE2FF",
                Pink = "#FFE3F2",
                Slate = "#EEF1F4",
            },
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("WhitePhosphor", "White Phosphor", new ThemeVariant("WhitePhosphor", ThemeVariant.Dark), new Palette
        {
            Window = "#0D1218",
            Panel = "#111821",
            Raised = "#17202B",
            Line = "#1F2A36",
            LineStrong = "#34465A",
            Accent = "#BFD9EE",
            Text = "#E8F0F6",
            TextSecondary = "#BFCDD8",
            TextMuted = "#94A5B4",
            Dim = "#4E5E6E",
            Selected = "#1C2836",
            SidePanel = "#0B1015",
            SidePanelLine = "#1F2A36",
            WarningBackground = "#2D2A1C",
            Warning = "#E9C46A",
            SuccessBackground = "#17291F",
            Success = "#9AD1A8",
            FaultBackground = "#2E1A1A",
            Fault = "#F08A80",
            FaultText = "#F6B5AE",
            Screen = "#070B0F",
            Hover = "#17202B",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("GraphiteCube", "Graphite Cube", new ThemeVariant("GraphiteCube", ThemeVariant.Dark), new Palette
        {
            Window = "#2B2B2B",
            Panel = "#232323",
            Raised = "#363636",
            Line = "#3E3E3E",
            LineStrong = "#5A5A5A",
            Accent = "#E8A848",
            Text = "#EDEDED",
            TextSecondary = "#C4C4C4",
            TextMuted = "#B4B4B4",
            Dim = "#666666",
            Selected = "#454545",
            SidePanel = "#1E1E1E",
            SidePanelLine = "#3A3A3A",
            WarningBackground = "#3D3322",
            Warning = "#E8A848",
            SuccessBackground = "#263526",
            Success = "#8FCB8F",
            FaultBackground = "#3D2525",
            Fault = "#F49D9B",
            FaultText = "#F4A9A6",
            Screen = "#000000",
            Hover = "#363636",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("Teletext", "Teletext", new ThemeVariant("Teletext", ThemeVariant.Dark), new Palette
        {
            Window = "#05060A",
            Panel = "#0C0E16",
            Raised = "#141826",
            Line = "#1E2436",
            LineStrong = "#33405E",
            Accent = "#00E5FF",
            Text = "#FFFFFF",
            TextSecondary = "#FFF04D",
            TextMuted = "#9FB2C8",
            Dim = "#4A5670",
            Selected = "#122A3A",
            SidePanel = "#0A0C13",
            SidePanelLine = "#1E2436",
            WarningBackground = "#2E2C08",
            Warning = "#FFF04D",
            SuccessBackground = "#0B2E15",
            Success = "#33FF66",
            FaultBackground = "#330D0D",
            Fault = "#FF5151",
            FaultText = "#FF9C9C",
            Screen = "#000000",
            Hover = "#141826",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("Ready", "Ready.", new ThemeVariant("Ready", ThemeVariant.Dark), new Palette
        {
            Window = "#2A2170",
            Panel = "#231B60",
            Raised = "#352A85",
            Line = "#3C3290",
            LineStrong = "#5A4FB0",
            Accent = "#B3ABFF",
            Text = "#E6E3FF",
            TextSecondary = "#C4BDFF",
            TextMuted = "#B3ADEE",
            Dim = "#6A61B8",
            Selected = "#40359A",
            SidePanel = "#1F1856",
            SidePanelLine = "#3C3290",
            WarningBackground = "#3E3550",
            Warning = "#F4D35E",
            SuccessBackground = "#21405A",
            Success = "#8EE6A2",
            FaultBackground = "#4A2350",
            Fault = "#FF9898",
            FaultText = "#FFB8B8",
            Screen = "#352879",
            Hover = "#352A85",
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("Platinum", "Platinum", new ThemeVariant("Platinum", ThemeVariant.Light), new Palette
        {
            Window = "#E6E6E6",
            Panel = "#DADADA",
            Raised = "#F2F2F2",
            Line = "#B8B8B8",
            LineStrong = "#8C8C8C",
            Accent = "#2B56A9",
            Text = "#111111",
            TextSecondary = "#333333",
            TextMuted = "#575757",
            Dim = "#9A9A9A",
            Selected = "#C6D3EA",
            SidePanel = "#D2D2D2",
            SidePanelLine = "#B0B0B0",
            WarningBackground = "#F3E3BE",
            Warning = "#7B5000",
            SuccessBackground = "#D4ECD9",
            Success = "#1E6B33",
            FaultBackground = "#F4D6D3",
            Fault = "#B3261E",
            FaultText = "#8C1D17",
            Screen = "#FFFFFF",
            Hover = "#F2F2F2",
            // Icon shades for a light background: the same set as the Light theme.
            Items = new ItemShades
            {
                Blue = "#0F62B8",
                Teal = "#006C7A",
                Indigo = "#3F4CC4",
                Violet = "#6B3FC0",
                Magenta = "#96309F",
                Pink = "#B0216F",
                Slate = "#4F5966",
            },
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("BeigeBox", "Beige Box", new ThemeVariant("BeigeBox", ThemeVariant.Light), new Palette
        {
            Window = "#ECE6D6",
            Panel = "#E1DAC6",
            Raised = "#F5F1E6",
            Line = "#C8BFA6",
            LineStrong = "#A39A80",
            Accent = "#006565",
            Text = "#1C1A14",
            TextSecondary = "#3B372C",
            TextMuted = "#5C5644",
            Dim = "#9E967E",
            Selected = "#BFE0DC",
            SidePanel = "#DCD3BC",
            SidePanelLine = "#C1B79C",
            WarningBackground = "#F1DFB0",
            Warning = "#7A5200",
            SuccessBackground = "#D3E6C9",
            Success = "#2A6A2A",
            FaultBackground = "#F1D2C9",
            Fault = "#A3241B",
            FaultText = "#86190F",
            Screen = "#008080",
            Hover = "#F5F1E6",
            // Icon shades for a light background: the same set as the Light theme.
            Items = new ItemShades
            {
                Blue = "#0F62B8",
                Teal = "#006C7A",
                Indigo = "#3F4CC4",
                Violet = "#6B3FC0",
                Magenta = "#96309F",
                Pink = "#B0216F",
                Slate = "#4F5966",
            },
        }) { Group = ThemeGroups.Retro });

        _themes.Add(new ThemeDefinition("MidnightInk", "Midnight Ink", new ThemeVariant("MidnightInk", ThemeVariant.Dark), new Palette
        {
            Window = "#0F1218",
            Panel = "#131720",
            Raised = "#1A1F2A",
            Line = "#232937",
            LineStrong = "#343C4E",
            Accent = "#40E0FF",
            Text = "#E6EAF2",
            TextSecondary = "#B7BFCE",
            TextMuted = "#8F98AA",
            Dim = "#4A5366",
            Selected = "#1C2433",
            SidePanel = "#0D1016",
            SidePanelLine = "#212735",
            WarningBackground = "#2E281A",
            Warning = "#F2B84B",
            SuccessBackground = "#14302A",
            Success = "#4FD69C",
            FaultBackground = "#331A1E",
            Fault = "#FF6B6B",
            FaultText = "#FFABAB",
            Screen = "#090B10",
            Hover = "#1A1F2A",
        }));

        _themes.Add(new ThemeDefinition("Fog", "Fog", new ThemeVariant("Fog", ThemeVariant.Light), new Palette
        {
            Window = "#F3F4F6",
            Panel = "#EBEDF0",
            Raised = "#FAFAFB",
            Line = "#D7DBE0",
            LineStrong = "#B4BBC5",
            Accent = "#3B4CCA",
            Text = "#15181E",
            TextSecondary = "#3A404B",
            TextMuted = "#5A616E",
            Dim = "#A2A9B4",
            Selected = "#DCE1F7",
            SidePanel = "#E6E9ED",
            SidePanelLine = "#D0D5DC",
            WarningBackground = "#F6E7C4",
            Warning = "#8A5800",
            SuccessBackground = "#D3EEDF",
            Success = "#1D6B45",
            FaultBackground = "#FADBD7",
            Fault = "#B42318",
            FaultText = "#912018",
            Screen = "#FFFFFF",
            Hover = "#FAFAFB",
            // Icon shades for a light background: the same set as the Light theme.
            Items = new ItemShades
            {
                Blue = "#0F62B8",
                Teal = "#006C7A",
                Indigo = "#3F4CC4",
                Violet = "#6B3FC0",
                Magenta = "#96309F",
                Pink = "#B0216F",
                Slate = "#4F5966",
            },
        }));

        _themes.Add(new ThemeDefinition("Glacier", "Glacier", new ThemeVariant("Glacier", ThemeVariant.Light), new Palette
        {
            Window = "#EEF4F7",
            Panel = "#E3EDF2",
            Raised = "#F7FAFC",
            Line = "#CADAE3",
            LineStrong = "#9FB6C3",
            Accent = "#0E6E7A",
            Text = "#10222B",
            TextSecondary = "#2F4652",
            TextMuted = "#4D6672",
            Dim = "#94AAB5",
            Selected = "#C9E6E8",
            SidePanel = "#DCE8EE",
            SidePanelLine = "#C3D5DF",
            WarningBackground = "#F4E4C0",
            Warning = "#875300",
            SuccessBackground = "#D2ECDC",
            Success = "#1E6B3F",
            FaultBackground = "#F6D7D2",
            Fault = "#AD2A1F",
            FaultText = "#8C1F16",
            Screen = "#FFFFFF",
            Hover = "#F7FAFC",
            // Icon shades for a light background: the same set as the Light theme.
            Items = new ItemShades
            {
                Blue = "#0F62B8",
                Teal = "#006C7A",
                Indigo = "#3F4CC4",
                Violet = "#6B3FC0",
                Magenta = "#96309F",
                Pink = "#B0216F",
                Slate = "#4F5966",
            },
        }));

        _themes.Add(new ThemeDefinition("GraphiteMint", "Graphite Mint", new ThemeVariant("GraphiteMint", ThemeVariant.Dark), new Palette
        {
            Window = "#1B1D1C",
            Panel = "#202322",
            Raised = "#272A29",
            Line = "#2F3331",
            LineStrong = "#444A47",
            Accent = "#7EE2B8",
            Text = "#E8ECEA",
            TextSecondary = "#BEC6C2",
            TextMuted = "#959E99",
            Dim = "#58605C",
            Selected = "#2A3330",
            SidePanel = "#181A19",
            SidePanelLine = "#2C302E",
            WarningBackground = "#33301F",
            Warning = "#E9C46A",
            SuccessBackground = "#1C3329",
            Success = "#7EE2B8",
            FaultBackground = "#3A2422",
            Fault = "#F2857B",
            FaultText = "#F7B6AF",
            Screen = "#121413",
            Hover = "#272A29",
        }));

        _themes.Add(new ThemeDefinition("DuskRose", "Dusk Rose", new ThemeVariant("DuskRose", ThemeVariant.Dark), new Palette
        {
            Window = "#1E1A22",
            Panel = "#231E28",
            Raised = "#2B2531",
            Line = "#352E3C",
            LineStrong = "#4C4356",
            Accent = "#F2A7C3",
            Text = "#EFE8F1",
            TextSecondary = "#CABFD0",
            TextMuted = "#A397AA",
            Dim = "#625869",
            Selected = "#352B3D",
            SidePanel = "#1A161E",
            SidePanelLine = "#322B39",
            WarningBackground = "#3A3122",
            Warning = "#F0C674",
            SuccessBackground = "#223428",
            Success = "#9ED8A8",
            FaultBackground = "#3E2228",
            Fault = "#FF8A8A",
            FaultText = "#FFBDBD",
            Screen = "#151218",
            Hover = "#2B2531",
        }));

        _themes.Add(new ThemeDefinition("Ember", "Ember", new ThemeVariant("Ember", ThemeVariant.Dark), new Palette
        {
            Window = "#1C1714",
            Panel = "#221C18",
            Raised = "#2A231E",
            Line = "#352C25",
            LineStrong = "#4E4137",
            Accent = "#FF8F4A",
            Text = "#F2EAE3",
            TextSecondary = "#CFC2B6",
            TextMuted = "#A8998C",
            Dim = "#66584C",
            Selected = "#36291F",
            SidePanel = "#181411",
            SidePanelLine = "#30281F",
            WarningBackground = "#3A3020",
            Warning = "#F2C14E",
            SuccessBackground = "#233322",
            Success = "#9BCF8E",
            FaultBackground = "#3D1F1B",
            Fault = "#FF6F61",
            FaultText = "#FFB2A9",
            Screen = "#140F0C",
            Hover = "#2A231E",
        }));

        _themes.Add(new ThemeDefinition("HighContrast", "High Contrast", new ThemeVariant("HighContrast", ThemeVariant.Dark), new Palette
        {
            Window = "#000000",
            Panel = "#000000",
            Raised = "#1A1A1A",
            Line = "#FFFFFF",
            LineStrong = "#FFFFFF",
            Accent = "#1F6FEB",
            Text = "#FFFFFF",
            TextSecondary = "#E0E0E0",
            Selected = "#1F6FEB",
            Hover = "#333333",
            SidePanel = "#000000",
            SidePanelLine = "#FFFFFF",
            WarningBackground = "#000000",
            Warning = "#FFFF00",
            SuccessBackground = "#000000",
            Success = "#00FF00",
            FaultBackground = "#000000",
            Fault = "#FF0000",
            FaultText = "#FF6666",
            Dim = "#555555",

            // Lighter than the other dark themes: the selected row is a strong blue.
            Items = new ItemShades
            {
                Blue = "#DCEEFF",
                Teal = "#C4F6FB",
                Indigo = "#E4E7FF",
                Violet = "#EFE4FF",
                Magenta = "#FBE2FF",
                Pink = "#FFE3F2",
                Slate = "#EEF1F4",
            },
        }) { Group = ThemeGroups.Accessible });
    }
}

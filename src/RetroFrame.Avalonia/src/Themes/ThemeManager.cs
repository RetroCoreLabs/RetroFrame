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
    public string SavedChoice => Mode + ";" + LightThemeId + ";" + DarkThemeId + (ColouredIcons ? string.Empty : ";" + PlainIcons);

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
    /// Chooses a theme for its own column (light or dark) at once.
    /// </summary>
    /// <remarks>
    /// The theme becomes its column's choice. In Light or Dark mode, picking a theme in the other column also
    /// switches the mode to that column, so a click always shows the theme picked. In Follow Windows mode the
    /// mode stays: Windows decides which column is in use.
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
        {
            LightThemeId = theme.Id;
            if (Mode == ThemeMode.Dark)
                Mode = ThemeMode.Light;
        }
        else
        {
            DarkThemeId = theme.Id;
            if (Mode == ThemeMode.Light)
                Mode = ThemeMode.Dark;
        }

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
        if (string.IsNullOrWhiteSpace(saved) || saved == FollowWindowsId)
            return;

        string[] parts = saved.Split(';');
        if (parts.Length == 3 || parts.Length == 4)
        {
            ColouredIcons = parts.Length == 3 || parts[3] != PlainIcons;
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
        }));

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
        }));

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
        }));
    }
}

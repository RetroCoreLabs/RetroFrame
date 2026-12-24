//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The three kinds of theme an app's own colours are chosen by (UI style guide section 18).
/// </summary>
public enum AppColourKind
{
    /// <summary>
    /// Every light theme.
    /// </summary>
    Light,

    /// <summary>
    /// Every dark theme outside the Accessible group.
    /// </summary>
    Dark,

    /// <summary>
    /// The Accessible (high-contrast) themes.
    /// </summary>
    HighContrast,
}

/// <summary>
/// App colour roles: colours an app adds to every theme, such as RetroSchematic's paper, ink, picked and traced
/// signal, simulation values and pin groups (UI style guide section 18, Ronny 2026-12-06).
/// </summary>
/// <remarks>
/// <para><b>Where a colour comes from</b></para>
/// The app gives three fixed sets with <see cref="RegisterAppColours"/>: one for light themes, one for dark themes and
/// one for the high-contrast (Accessible) themes. The theme in use picks the set by its kind
/// (<see cref="KindOf"/>). The user can make ONE set of their own per kind (<see cref="SetUserAppColours"/>); it then
/// replaces the fixed set for every theme of that kind, and <see cref="ClearUserAppColours"/> goes back to the fixed one.
/// <para><b>Use in the app</b></para>
/// Each role is a brush in the application's resources under <see cref="AppColourKey"/>
/// (<c>{DynamicResource AppColour.paper}</c>); it changes at once when the theme or a set changes. Colours written in
/// code are not allowed (section 9).
/// <para><b>Files</b></para>
/// A user set is one file in the themes folder, named <c>&lt;app&gt;.&lt;kind&gt;.colours</c> (not .json, so it is
/// never read as a theme), holding role names and #RRGGBB colours. Files are read when the app registers its colours
/// and again by <see cref="LoadUserThemes"/>.
/// </remarks>
public sealed partial class ThemeManager
{
    // The colour files are written indented; that setting is on ThemeJsonContext, whose generated code reads and
    // writes them (it was a JsonSerializerOptions field here until 2026-12-24).

    // Per app: the fixed sets, by kind.
    private readonly Dictionary<string, Dictionary<AppColourKind, Dictionary<string, Color>>> _appFixed =
        new Dictionary<string, Dictionary<AppColourKind, Dictionary<string, Color>>>(StringComparer.Ordinal);

    // Per app: the user's own sets, by kind; a kind missing here uses the fixed set.
    private readonly Dictionary<string, Dictionary<AppColourKind, Dictionary<string, Color>>> _appUser =
        new Dictionary<string, Dictionary<AppColourKind, Dictionary<string, Color>>>(StringComparer.Ordinal);

    /// <summary>
    /// Raised when an app registers its colours, or a user set is made, changed or removed, so an editor can show it.
    /// </summary>
    public event Action? AppColoursChanged;

    /// <summary>
    /// Gets the apps that registered colours, in the order they did.
    /// </summary>
    public IReadOnlyList<string> AppColourApps
    {
        get
        {
            List<string> apps = new List<string>(_appFixed.Count);
            foreach (string app in _appFixed.Keys)
                apps.Add(app);
            return apps;
        }
    }

    /// <summary>
    /// Gets an app's colour role names, in the order its light set gave them.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <returns>
    /// The role names; empty when the app registered none.
    /// </returns>
    public IReadOnlyList<string> AppColourRoles(string app)
    {
        List<string> roles = new List<string>();
        if (_appFixed.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? sets))
        {
            foreach (string role in sets[AppColourKind.Light].Keys)
                roles.Add(role);
        }

        return roles;
    }

    /// <summary>
    /// Gets the resource key of an app colour role's brush.
    /// </summary>
    /// <param name="role">
    /// The role's name, for example "paper".
    /// </param>
    /// <returns>
    /// The key, for example "AppColour.paper".
    /// </returns>
    public static string AppColourKey(string role) => "AppColour." + role;

    /// <summary>
    /// Gets the kind of a theme, which picks the app colour set: Accessible themes are high contrast, the rest light or
    /// dark.
    /// </summary>
    /// <param name="theme">
    /// The theme.
    /// </param>
    /// <returns>
    /// Its kind.
    /// </returns>
    public static AppColourKind KindOf(ThemeDefinition theme)
    {
        if (theme.Group == ThemeGroups.Accessible)
            return AppColourKind.HighContrast;
        return theme.IsLight ? AppColourKind.Light : AppColourKind.Dark;
    }

    /// <summary>
    /// Gets the kind of the theme in use.
    /// </summary>
    public AppColourKind ActiveKind
    {
        get
        {
            ThemeDefinition? theme = Find(ActiveThemeId);
            return theme == null ? AppColourKind.Light : KindOf(theme);
        }
    }

    /// <summary>
    /// Adds an app's own colour roles to every theme, with a fixed set for each kind of theme, and reads the user's own
    /// sets from the themes folder if it is known.
    /// </summary>
    /// <param name="app">
    /// The app's name, used in the user set's file name ("RetroSchematic").
    /// </param>
    /// <param name="light">
    /// The colours for light themes, by role name.
    /// </param>
    /// <param name="dark">
    /// The colours for dark themes; the same roles.
    /// </param>
    /// <param name="highContrast">
    /// The colours for the high-contrast themes; the same roles.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The three sets do not name the same roles.
    /// </exception>
    public void RegisterAppColours(string app, IReadOnlyDictionary<string, Color> light, IReadOnlyDictionary<string, Color> dark, IReadOnlyDictionary<string, Color> highContrast)
    {
        if (!SameRoles(light, dark) || !SameRoles(light, highContrast))
            throw new ArgumentException("The light, dark and high-contrast sets must name the same roles.");
        Dictionary<AppColourKind, Dictionary<string, Color>> sets = new Dictionary<AppColourKind, Dictionary<string, Color>>
        {
            [AppColourKind.Light] = new Dictionary<string, Color>(light, StringComparer.Ordinal),
            [AppColourKind.Dark] = new Dictionary<string, Color>(dark, StringComparer.Ordinal),
            [AppColourKind.HighContrast] = new Dictionary<string, Color>(highContrast, StringComparer.Ordinal),
        };
        _appFixed[app] = sets;
        LoadAppColourFiles(app);
        ApplyAppColours();
        AppColoursChanged?.Invoke();
    }

    /// <summary>
    /// Takes an app's colours away again (its fixed sets, its loaded user sets and its brushes); the user's files stay.
    /// For a test that registered colours, so the next test starts clean.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    public void RemoveAppColours(string app)
    {
        if (!_appFixed.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? sets))
            return;
        if (_app != null)
        {
            foreach (string role in sets[AppColourKind.Light].Keys)
                _app.Resources.Remove(AppColourKey(role));
        }

        _appFixed.Remove(app);
        _appUser.Remove(app);
        AppColoursChanged?.Invoke();
    }

    /// <summary>
    /// Gets the colours an app's roles have now, for the theme in use.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <returns>
    /// The colours by role; empty when the app registered none.
    /// </returns>
    public IReadOnlyDictionary<string, Color> CurrentAppColours(string app) => AppColours(app, ActiveKind);

    /// <summary>
    /// Gets the colours an app's roles have for one kind of theme: the user's own set when there is one, otherwise the
    /// fixed set.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <param name="kind">
    /// The kind of theme.
    /// </param>
    /// <returns>
    /// The colours by role; empty when the app registered none.
    /// </returns>
    public IReadOnlyDictionary<string, Color> AppColours(string app, AppColourKind kind)
    {
        if (_appUser.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? user) && user.TryGetValue(kind, out Dictionary<string, Color>? own))
            return own;
        if (_appFixed.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? sets))
            return sets[kind];
        return new Dictionary<string, Color>();
    }

    /// <summary>
    /// Gets a value indicating whether the user has their own set for a kind of theme.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <param name="kind">
    /// The kind of theme.
    /// </param>
    /// <returns>
    /// True when the user's own set replaces the fixed one.
    /// </returns>
    public bool HasUserAppColours(string app, AppColourKind kind) =>
        _appUser.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? user) && user.ContainsKey(kind);

    /// <summary>
    /// Makes or changes the user's own set for a kind of theme, saves its file and shows it at once when that kind is in
    /// use. Roles left out keep the fixed set's colour.
    /// </summary>
    /// <param name="app">
    /// The app's name; it must have registered its colours.
    /// </param>
    /// <param name="kind">
    /// The kind of theme.
    /// </param>
    /// <param name="colours">
    /// The colours by role; a role the app does not have is ignored.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The app registered no colours.
    /// </exception>
    public void SetUserAppColours(string app, AppColourKind kind, IReadOnlyDictionary<string, Color> colours)
    {
        if (!_appFixed.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? sets))
            throw new InvalidOperationException(app + " registered no colours.");
        Dictionary<string, Color> own = new Dictionary<string, Color>(sets[kind], StringComparer.Ordinal);
        foreach (KeyValuePair<string, Color> pair in colours)
        {
            if (own.ContainsKey(pair.Key))
                own[pair.Key] = pair.Value;
        }

        if (!_appUser.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? user))
        {
            user = new Dictionary<AppColourKind, Dictionary<string, Color>>();
            _appUser[app] = user;
        }

        user[kind] = own;
        SaveAppColourFile(app, kind, own);
        ApplyAppColours();
        AppColoursChanged?.Invoke();
    }

    /// <summary>
    /// Removes the user's own set for a kind of theme and its file, going back to the fixed set.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <param name="kind">
    /// The kind of theme.
    /// </param>
    public void ClearUserAppColours(string app, AppColourKind kind)
    {
        if (_appUser.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? user))
            user.Remove(kind);
        string? file = AppColourFile(app, kind);
        if (file != null && File.Exists(file))
            File.Delete(file);
        ApplyAppColours();
        AppColoursChanged?.Invoke();
    }

    /// <summary>
    /// Gets the file of a user set; null while the themes folder is not known.
    /// </summary>
    /// <param name="app">
    /// The app's name.
    /// </param>
    /// <param name="kind">
    /// The kind of theme.
    /// </param>
    /// <returns>
    /// The file's full path, or null.
    /// </returns>
    public string? AppColourFile(string app, AppColourKind kind) =>
        _themesFolder == null ? null : Path.Combine(_themesFolder, app + "." + kind + ".colours");

    // Puts every registered app's colours for the theme in use into the application's resources.
    private void ApplyAppColours()
    {
        if (_app == null)
            return;
        AppColourKind kind = ActiveKind;
        foreach (string app in _appFixed.Keys)
        {
            IReadOnlyDictionary<string, Color> colours = AppColours(app, kind);
            foreach (KeyValuePair<string, Color> pair in colours)
                _app.Resources[AppColourKey(pair.Key)] = new SolidColorBrush(pair.Value);
        }
    }

    // Reads every registered app's user sets again (the themes folder changed).
    private void LoadAllAppColourFiles()
    {
        foreach (string app in _appFixed.Keys)
            LoadAppColourFiles(app);
        ApplyAppColours();
    }

    // Reads one app's user sets; a file that cannot be read is left out (the fixed set is used), never a crash.
    private void LoadAppColourFiles(string app)
    {
        _appUser.Remove(app);
        if (_themesFolder == null || !_appFixed.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? sets))
            return;
        AppColourKind[] kinds = new AppColourKind[] { AppColourKind.Light, AppColourKind.Dark, AppColourKind.HighContrast };
        for (int k = 0; k < kinds.Length; k++)
        {
            string? file = AppColourFile(app, kinds[k]);
            if (file == null || !File.Exists(file))
                continue;
            try
            {
                Dictionary<string, string>? read = JsonSerializer.Deserialize(File.ReadAllText(file), ThemeJsonContext.Default.DictionaryStringString);
                if (read == null)
                    continue;
                Dictionary<string, Color> own = new Dictionary<string, Color>(sets[kinds[k]], StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> pair in read)
                {
                    if (own.ContainsKey(pair.Key) && Color.TryParse(pair.Value, out Color colour))
                        own[pair.Key] = colour;
                }

                if (!_appUser.TryGetValue(app, out Dictionary<AppColourKind, Dictionary<string, Color>>? user))
                {
                    user = new Dictionary<AppColourKind, Dictionary<string, Color>>();
                    _appUser[app] = user;
                }

                user[kinds[k]] = own;
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                // Unreadable: the fixed set stays in use.
            }
        }
    }

    private void SaveAppColourFile(string app, AppColourKind kind, Dictionary<string, Color> colours)
    {
        string? file = AppColourFile(app, kind);
        if (file == null)
            return;
        Dictionary<string, string> written = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, Color> pair in colours)
            written[pair.Key] = "#" + pair.Value.R.ToString("X2") + pair.Value.G.ToString("X2") + pair.Value.B.ToString("X2");
        File.WriteAllText(file, JsonSerializer.Serialize(written, ThemeJsonContext.Default.DictionaryStringString));
    }

    private static bool SameRoles(IReadOnlyDictionary<string, Color> a, IReadOnlyDictionary<string, Color> b)
    {
        if (a.Count != b.Count)
            return false;
        foreach (string role in a.Keys)
        {
            if (!b.ContainsKey(role))
                return false;
        }

        return true;
    }
}

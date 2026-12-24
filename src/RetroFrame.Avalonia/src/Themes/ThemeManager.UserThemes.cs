//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Avalonia.Media;
using Avalonia.Styling;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// User themes: made by the user as a new theme or a copy of any theme, one file each, saved by the manager itself
/// (UI style guide section 17).
/// </summary>
/// <remarks>
/// <para><b>Files</b></para>
/// One file per theme, its name plus .json, in the themes folder (normally <c>AppFolders.Themes</c>, Documents, the
/// app's name, Themes). The app calls <see cref="LoadUserThemes"/> at start, before the first window; a file that cannot
/// be read is skipped and named in the result, never a crash.
/// <para><b>Rules</b></para>
/// Only user themes can be changed, renamed or deleted. A user theme keeps its id when renamed, so a saved theme choice
/// still finds it. <see cref="UserThemeChanged"/> is raised once for each change.
/// </remarks>
public sealed partial class ThemeManager
{
    /// <summary>
    /// The start of every user theme's id.
    /// </summary>
    public const string UserThemePrefix = "User-";

    // The theme files are written indented; that setting is on ThemeJsonContext, whose generated code reads and
    // writes them (it was a JsonSerializerOptions field here until 2026-12-24).

    private readonly List<string> _userIds = new List<string>();
    private string? _themesFolder;

    /// <summary>
    /// What happened to a user theme.
    /// </summary>
    /// <param name="themeId">
    /// The theme's id.
    /// </param>
    /// <param name="change">
    /// Made, changed (a colour or its name) or deleted.
    /// </param>
    public delegate void UserThemeChangedHandler(string themeId, UserThemeChange change);

    /// <summary>
    /// Raised once when a user theme is made, changed or deleted.
    /// </summary>
    public event UserThemeChangedHandler? UserThemeChanged;

    /// <summary>
    /// Gets the names of the colours a user theme has, in the order an editor shows them: the palette's own names, then
    /// the item colours as "Items.Blue" and so on.
    /// </summary>
    public static IReadOnlyList<string> ColourRoles { get; } = MakeRoles();

    /// <summary>
    /// Gets the folder the user themes are kept in; null before <see cref="LoadUserThemes"/>.
    /// </summary>
    public string? ThemesFolder => _themesFolder;

    /// <summary>
    /// Tells whether a theme is the user's own, so it can be changed, renamed and deleted.
    /// </summary>
    /// <param name="themeId">
    /// The theme's id.
    /// </param>
    /// <returns>
    /// True for a user theme.
    /// </returns>
    public bool IsUserTheme(string themeId)
    {
        return IndexOfUser(themeId) >= 0;
    }

    /// <summary>
    /// Reads every user theme in a folder and adds it to <see cref="Themes"/>; call at start, before the first window.
    /// </summary>
    /// <param name="folder">
    /// The themes folder; made when missing.
    /// </param>
    /// <returns>
    /// One plain line per file that was skipped and why; empty when all were read.
    /// </returns>
    public IReadOnlyList<string> LoadUserThemes(string folder)
    {
        _themesFolder = folder;
        Directory.CreateDirectory(folder);
        for (int i = _userIds.Count - 1; i >= 0; i--)
            RemoveTheme(_userIds[i]);
        _userIds.Clear();

        List<string> skipped = new List<string>();
        string[] files = Directory.GetFiles(folder, "*.json");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < files.Length; i++)
        {
            string file = Path.GetFileName(files[i]);
            try
            {
                UserThemeFile? read = JsonSerializer.Deserialize(File.ReadAllText(files[i]), ThemeJsonContext.Default.UserThemeFile);
                string? problem = read == null ? "it is empty" : Check(read);
                if (problem == null && Find(read!.Id) != null)
                    problem = "another theme has the id " + read.Id;
                if (problem == null && NameTaken(read!.Name, null))
                    problem = "another theme is called " + read.Name;
                if (problem != null)
                {
                    skipped.Add(file + ": " + problem);
                    continue;
                }

                AddUser(read!);
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                skipped.Add(file + ": " + e.Message);
            }
        }

        // The app colour sets of the user live in the same folder (section 18).
        LoadAllAppColourFiles();
        return skipped;
    }

    /// <summary>
    /// Makes a user theme and saves its file.
    /// </summary>
    /// <param name="name">
    /// Its name, shown in the theme lists and used as its file name; it must be new and a plain file name.
    /// </param>
    /// <param name="copyFromId">
    /// The theme to copy, any theme; null starts from scratch, which is the built-in Light or Retro Dark colours.
    /// </param>
    /// <param name="dark">
    /// From scratch only: a dark theme; a copy is dark when what it copies is.
    /// </param>
    /// <returns>
    /// The new theme's id.
    /// </returns>
    public string CreateUserTheme(string name, string? copyFromId, bool dark)
    {
        RequireFolder();
        CheckName(name, null);
        ThemeDefinition? from = copyFromId != null ? Find(copyFromId) : Find(dark ? DefaultDarkThemeId : DefaultLightThemeId);
        if (from == null)
            throw new ArgumentException("There is no theme " + copyFromId + ".", nameof(copyFromId));
        UserThemeFile file = new UserThemeFile
        {
            Id = UserThemePrefix + Guid.NewGuid().ToString("N").Substring(0, 8),
            Name = name.Trim(),
            Dark = copyFromId != null ? !from.IsLight : dark,
            Palette = Copy(from.Palette),
        };
        Save(file, null);
        AddUser(file);
        UserThemeChanged?.Invoke(file.Id, UserThemeChange.Created);
        return file.Id;
    }

    /// <summary>
    /// Tells whether a colour may be left empty, so it takes another colour (muted text takes secondary text, an off
    /// light takes the strong line, the machine screen a fixed near-black).
    /// </summary>
    /// <param name="role">
    /// One of <see cref="ColourRoles"/>.
    /// </param>
    /// <returns>
    /// True when empty is allowed.
    /// </returns>
    public static bool MayBeEmpty(string role)
    {
        (object owner, PropertyInfo property) = Role(new Palette(), role);
        return ((string?)property.GetValue(owner) ?? string.Empty).Length == 0;
    }

    /// <summary>
    /// Reads one colour of any theme.
    /// </summary>
    /// <param name="themeId">
    /// The theme.
    /// </param>
    /// <param name="role">
    /// One of <see cref="ColourRoles"/>.
    /// </param>
    /// <returns>
    /// The colour as written in the theme, such as "#1E1E1E"; empty when the theme leaves it to a default.
    /// </returns>
    public string GetColour(string themeId, string role)
    {
        ThemeDefinition theme = Find(themeId) ?? throw new ArgumentException("There is no theme " + themeId + ".", nameof(themeId));
        (object owner, PropertyInfo property) = Role(theme.Palette, role);
        return (string)property.GetValue(owner)!;
    }

    /// <summary>
    /// Changes one colour of a user theme, saves it, and shows it at once when the theme is in use.
    /// </summary>
    /// <param name="themeId">
    /// A user theme.
    /// </param>
    /// <param name="role">
    /// One of <see cref="ColourRoles"/>.
    /// </param>
    /// <param name="colour">
    /// The colour, such as "#1E1E1E"; empty where <see cref="MayBeEmpty"/> allows it.
    /// </param>
    public void SetUserColour(string themeId, string role, string colour)
    {
        ThemeDefinition theme = RequireUser(themeId);
        if (!(colour.Length == 0 && MayBeEmpty(role)) && !Color.TryParse(colour, out _))
            throw new ArgumentException("\"" + colour + "\" is not a colour; write it like #1E1E1E.", nameof(colour));
        (object owner, PropertyInfo property) = Role(theme.Palette, role);
        property.SetValue(owner, colour);
        Save(ToFile(theme), theme.DisplayName);
        if (_app != null)
            _app.Resources.ThemeDictionaries[theme.Variant] = BuildBrushDictionary(theme.Palette);
        UserThemeChanged?.Invoke(themeId, UserThemeChange.Changed);
    }

    /// <summary>
    /// Puts a user theme in another group of the picker, and saves it in the theme's file.
    /// </summary>
    /// <param name="themeId">
    /// A user theme.
    /// </param>
    /// <param name="group">
    /// One of <see cref="ThemeGroups.All"/>.
    /// </param>
    public void SetUserThemeGroup(string themeId, string group)
    {
        ThemeDefinition theme = RequireUser(themeId);
        if (System.Array.IndexOf(ThemeGroups.All, group) < 0)
            throw new ArgumentException("There is no theme group " + group + ".", nameof(group));
        ThemeDefinition moved = new ThemeDefinition(theme.Id, theme.DisplayName, theme.Variant, theme.Palette) { Group = group };
        _themes[_themes.IndexOf(theme)] = moved;
        Save(ToFile(moved), null);
        UserThemeChanged?.Invoke(themeId, UserThemeChange.Changed);
    }

    /// <summary>
    /// Renames a user theme and its file; its id stays, so a saved choice still finds it.
    /// </summary>
    /// <param name="themeId">
    /// A user theme.
    /// </param>
    /// <param name="name">
    /// The new name; it must be new and a plain file name.
    /// </param>
    public void RenameUserTheme(string themeId, string name)
    {
        ThemeDefinition theme = RequireUser(themeId);
        CheckName(name, themeId);
        string old = theme.DisplayName;
        ThemeDefinition renamed = new ThemeDefinition(theme.Id, name.Trim(), theme.Variant, theme.Palette) { Group = theme.Group };
        _themes[_themes.IndexOf(theme)] = renamed;
        Save(ToFile(renamed), old);
        UserThemeChanged?.Invoke(themeId, UserThemeChange.Changed);
    }

    /// <summary>
    /// Deletes a user theme and its file. When it is in use, the built-in theme of the same kind takes its place.
    /// </summary>
    /// <param name="themeId">
    /// A user theme.
    /// </param>
    public void DeleteUserTheme(string themeId)
    {
        ThemeDefinition theme = RequireUser(themeId);
        File.Delete(FileFor(theme.DisplayName));
        bool wasLight = string.Equals(LightThemeId, themeId, StringComparison.OrdinalIgnoreCase);
        bool wasDark = string.Equals(DarkThemeId, themeId, StringComparison.OrdinalIgnoreCase);
        RemoveTheme(themeId);
        _userIds.RemoveAt(IndexOfUser(themeId));
        if (wasLight)
            LightThemeId = DefaultLightThemeId;
        if (wasDark)
            DarkThemeId = DefaultDarkThemeId;
        if (wasLight || wasDark)
            Refresh(persist: true);
        UserThemeChanged?.Invoke(themeId, UserThemeChange.Deleted);
    }

    private static List<string> MakeRoles()
    {
        List<string> roles = new List<string>();
        PropertyInfo[] own = typeof(Palette).GetProperties();
        for (int i = 0; i < own.Length; i++)
        {
            if (own[i].PropertyType == typeof(string))
                roles.Add(own[i].Name);
        }

        PropertyInfo[] items = typeof(ItemShades).GetProperties();
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].PropertyType == typeof(string))
                roles.Add("Items." + items[i].Name);
        }

        return roles;
    }

    // The object and property behind a role name: the palette itself, or its item colours.
    private static (object Owner, PropertyInfo Property) Role(Palette palette, string role)
    {
        bool item = role.StartsWith("Items.", StringComparison.Ordinal);
        object owner = item ? palette.Items : palette;
        PropertyInfo? property = owner.GetType().GetProperty(item ? role.Substring(6) : role);
        if (property == null || property.PropertyType != typeof(string))
            throw new ArgumentException("There is no colour called " + role + ".", nameof(role));
        return (owner, property);
    }

    private static Palette Copy(Palette p)
    {
        return JsonSerializer.Deserialize(JsonSerializer.Serialize(p, ThemeJsonContext.Default.Palette), ThemeJsonContext.Default.Palette)!;
    }

    // A file read from disk must name its theme, and every colour in it must be a colour (or empty where allowed).
    private static string? Check(UserThemeFile f)
    {
        if (string.IsNullOrWhiteSpace(f.Id) || !f.Id.StartsWith(UserThemePrefix, StringComparison.Ordinal))
            return "it has no user theme id";
        if (string.IsNullOrWhiteSpace(f.Name))
            return "it has no name";
        if (f.Palette == null)
            return "it has no colours";
        for (int i = 0; i < ColourRoles.Count; i++)
        {
            (object owner, PropertyInfo property) = Role(f.Palette, ColourRoles[i]);
            string? value = (string?)property.GetValue(owner);
            if (string.IsNullOrEmpty(value))
            {
                if (property.GetValue(owner is Palette ? new Palette() : new ItemShades()) is string def && def.Length == 0)
                    continue;
                return ColourRoles[i] + " is missing";
            }

            if (!Color.TryParse(value, out _))
                return ColourRoles[i] + " is not a colour: " + value;
        }

        return null;
    }

    private void AddUser(UserThemeFile f)
    {
        ThemeVariant variant = new ThemeVariant(f.Id, f.Dark ? ThemeVariant.Dark : ThemeVariant.Light);
        ThemeDefinition def = new ThemeDefinition(f.Id, f.Name, variant, f.Palette!) { Group = string.IsNullOrEmpty(f.Group) ? ThemeGroups.Yours : f.Group };
        _themes.Add(def);
        _userIds.Add(f.Id);
        if (_app != null)
            _app.Resources.ThemeDictionaries[variant] = BuildBrushDictionary(def.Palette);
    }

    private void RemoveTheme(string themeId)
    {
        ThemeDefinition? def = Find(themeId);
        if (def == null)
            return;
        _themes.Remove(def);
        _app?.Resources.ThemeDictionaries.Remove(def.Variant);
    }

    private int IndexOfUser(string themeId)
    {
        for (int i = 0; i < _userIds.Count; i++)
        {
            if (string.Equals(_userIds[i], themeId, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    private ThemeDefinition RequireUser(string themeId)
    {
        RequireFolder();
        if (!IsUserTheme(themeId))
            throw new InvalidOperationException(themeId + " is not a user theme; only those can be changed.");
        return Find(themeId)!;
    }

    private void RequireFolder()
    {
        if (_themesFolder == null)
            throw new InvalidOperationException("LoadUserThemes has not been called, so there is no themes folder.");
    }

    private bool NameTaken(string name, string? exceptId)
    {
        for (int i = 0; i < _themes.Count; i++)
        {
            if (string.Equals(_themes[i].DisplayName, name.Trim(), StringComparison.OrdinalIgnoreCase)
                && !string.Equals(_themes[i].Id, exceptId, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void CheckName(string name, string? exceptId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("A theme name must be a plain file name.", nameof(name));
        if (NameTaken(name, exceptId))
            throw new ArgumentException("There is a theme called " + name.Trim() + " already.", nameof(name));
    }

    private string FileFor(string name)
    {
        return Path.Combine(_themesFolder!, name + ".json");
    }

    private UserThemeFile ToFile(ThemeDefinition def)
    {
        return new UserThemeFile { Id = def.Id, Name = def.DisplayName, Dark = !def.IsLight, Palette = def.Palette, Group = def.Group };
    }

    // Writes the file under its name; after a rename the old file goes. Written whole to a side file first, so a crash
    // half-way leaves the old file as it was.
    private void Save(UserThemeFile f, string? oldName)
    {
        string path = FileFor(f.Name);
        string side = path + ".new";
        File.WriteAllText(side, JsonSerializer.Serialize(f, ThemeJsonContext.Default.UserThemeFile));
        File.Move(side, path, overwrite: true);
        if (oldName != null && !string.Equals(oldName, f.Name, StringComparison.Ordinal))
        {
            string old = FileFor(oldName);
            if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }
    }

    // The shape of one theme file. Internal, not private: ThemeJsonContext names it, so the compiler can write its
    // JSON reading and writing code.
    internal sealed class UserThemeFile
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public bool Dark { get; set; }

        public Palette? Palette { get; set; }

        // The picker group; missing in files written before groups existed, which then go in Your themes.
        public string? Group { get; set; }
    }
}

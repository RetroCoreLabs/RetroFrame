//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using NUnit.Framework;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// User themes: made new or as a copy, colours changed live and saved, renamed, deleted, read back at start with bad
/// files skipped and named. Every test uses its own temporary themes folder.
/// </summary>
[TestFixture]
public class UserThemesTests
{
    private string _folder = string.Empty;
    private string _before = string.Empty;

    /// <summary>
    /// A fresh, empty themes folder, and the theme choice remembered.
    /// </summary>
    [SetUp]
    public void MakeFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "RetroFrameThemes-" + Guid.NewGuid().ToString("N"));
        _before = ThemeManager.Instance.SavedChoice;
        Assert.That(ThemeManager.Instance.LoadUserThemes(_folder), Is.Empty);
    }

    /// <summary>
    /// The user themes are taken away again, the choice put back, and the folder deleted.
    /// </summary>
    [TearDown]
    public void RemoveFolder()
    {
        string empty = Path.Combine(_folder, "empty");
        ThemeManager.Instance.LoadUserThemes(empty);
        if (Application.Current != null)
            ThemeManager.Instance.Initialize(Application.Current, _before, null);
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A new theme from scratch and a copy of Nord: each has its file and its place in the list, the event says so,
    /// and a copy of a dark theme is dark.
    /// </summary>
    [AvaloniaTest]
    public void Create_FromScratchAndAsACopy()
    {
        ThemeManager themes = ThemeManager.Instance;
        List<string> heard = new List<string>();
        ThemeManager.UserThemeChangedHandler listen = (id, change) => heard.Add(change + " " + id);
        themes.UserThemeChanged += listen;
        try
        {
            string mine = themes.CreateUserTheme("My Light", null, dark: false);
            string nord = themes.CreateUserTheme("My Nord", "Nord", dark: false);
            Assert.That(File.Exists(Path.Combine(_folder, "My Light.json")) && File.Exists(Path.Combine(_folder, "My Nord.json")), Is.True);
            Assert.That(themes.IsUserTheme(mine) && themes.IsUserTheme(nord), Is.True);
            Assert.That(themes.IsUserTheme("Nord"), Is.False);
            Assert.That(themes.Find(mine)!.IsLight, Is.True);
            Assert.That(themes.Find(nord)!.IsLight, Is.False, "A copy of a dark theme is dark");
            Assert.That(themes.GetColour(nord, "Window"), Is.EqualTo(themes.GetColour("Nord", "Window")));
            Assert.That(heard, Is.EqualTo(new[] { "Created " + mine, "Created " + nord }), "One event each");
            Assert.Throws<ArgumentException>(() => themes.CreateUserTheme("nord", null, true), "Names are not reused");
            Assert.Throws<ArgumentException>(() => themes.CreateUserTheme("a/b", null, true));
            Assert.Throws<InvalidOperationException>(() => themes.SetUserColour("Nord", "Window", "#000000"), "Built-in themes stay as they are");
        }
        finally
        {
            themes.UserThemeChanged -= listen;
        }
    }

    /// <summary>
    /// A colour changed in the theme in use shows at once and is in the file; the contrast check sees it.
    /// </summary>
    [AvaloniaTest]
    public void SetColour_LiveAndSaved()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty);
        string id = themes.CreateUserTheme("Night", "RetroDark", dark: true);
        Assert.That(themes.Apply(id, persist: false), Is.True);
        themes.SetUserColour(id, "Window", "#102030");
        Assert.That(Window(), Is.EqualTo(Color.Parse("#102030")), "Shown at once");
        Assert.That(File.ReadAllText(Path.Combine(_folder, "Night.json")), Does.Contain("#102030"));
        themes.SetUserColour(id, "Items.Blue", "#0000FF");
        Assert.That(themes.GetColour(id, "Items.Blue"), Is.EqualTo("#0000FF"));
        Assert.Throws<ArgumentException>(() => themes.SetUserColour(id, "Window", "blueish"));
        Assert.Throws<ArgumentException>(() => themes.SetUserColour(id, "NoSuchColour", "#000000"));

        Assert.That(Contrast.Problems(themes.Find(id)!.Palette), Is.Empty);
        themes.SetUserColour(id, "Text", "#102030");
        Assert.That(Contrast.Problems(themes.Find(id)!.Palette), Has.Some.StartsWith("Text on Window"), "The check sees the change");
    }

    /// <summary>
    /// A rename keeps the id and moves the file; deleting the theme in use falls back to the built-in one.
    /// </summary>
    [AvaloniaTest]
    public void RenameAndDelete()
    {
        ThemeManager themes = ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        Assert.That(themes.LoadUserThemes(_folder), Is.Empty);
        string id = themes.CreateUserTheme("Old name", null, dark: true);
        themes.RenameUserTheme(id, "New name");
        Assert.That(themes.Find(id)!.DisplayName, Is.EqualTo("New name"));
        Assert.That(File.Exists(Path.Combine(_folder, "New name.json")), Is.True);
        Assert.That(File.Exists(Path.Combine(_folder, "Old name.json")), Is.False);
        Assert.Throws<ArgumentException>(() => themes.RenameUserTheme(id, "Nord"));

        Assert.That(themes.Apply(id, persist: false), Is.True);
        themes.DeleteUserTheme(id);
        Assert.That(themes.Find(id), Is.Null);
        Assert.That(File.Exists(Path.Combine(_folder, "New name.json")), Is.False);
        Assert.That(themes.DarkThemeId, Is.EqualTo(ThemeManager.DefaultDarkThemeId), "The built-in dark theme takes its place");
    }

    /// <summary>
    /// At start the good files are read and each bad one is skipped and named.
    /// </summary>
    [AvaloniaTest]
    public void Load_SkipsAndNamesBadFiles()
    {
        ThemeManager themes = ThemeManager.Instance;
        string id = themes.CreateUserTheme("Good", "Light", dark: false);
        File.WriteAllText(Path.Combine(_folder, "Broken.json"), "{ not json");
        string good = File.ReadAllText(Path.Combine(_folder, "Good.json"));
        File.WriteAllText(Path.Combine(_folder, "BadColour.json"), good.Replace(id, "User-bad00000").Replace("\"Good\"", "\"BadColour\"").Replace(themes.GetColour(id, "Window"), "blueish"));

        IReadOnlyList<string> skipped = themes.LoadUserThemes(_folder);
        Assert.That(themes.IsUserTheme(id), Is.True, "The good one is read back");
        Assert.That(skipped.Count, Is.EqualTo(2));
        Assert.That(skipped[0], Does.StartWith("BadColour.json: Window is not a colour"));
        Assert.That(skipped[1], Does.StartWith("Broken.json: "));
    }

    private static Color Window()
    {
        // Read through an open window, as the app's own windows see it.
        global::Avalonia.Controls.Window w = new global::Avalonia.Controls.Window();
        w.Show();
        try
        {
            Assert.That(w.TryFindResource(ThemeKeys.Window, w.ActualThemeVariant, out object? brush), Is.True);
            return ((ISolidColorBrush)brush!).Color;
        }
        finally
        {
            w.Close();
        }
    }
}

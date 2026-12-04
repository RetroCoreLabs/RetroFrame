//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia.Styling;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// One theme the user can pick: an id that is saved, the name shown, the Avalonia theme variant and the colours.
/// </summary>
public sealed class ThemeDefinition
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeDefinition"/> class.
    /// </summary>
    /// <param name="id">
    /// The id saved with the user's choice; never change it for an existing theme.
    /// </param>
    /// <param name="displayName">
    /// The name shown in the theme picker.
    /// </param>
    /// <param name="variant">
    /// The Avalonia theme variant the theme's brushes are registered under.
    /// </param>
    /// <param name="palette">
    /// The theme's colours.
    /// </param>
    public ThemeDefinition(string id, string displayName, ThemeVariant variant, Palette palette)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        Variant = variant ?? throw new ArgumentNullException(nameof(variant));
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
    }

    /// <summary>
    /// Gets the id saved with the user's choice.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the name shown in the theme picker.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Gets the Avalonia theme variant the theme's brushes are registered under.
    /// </summary>
    public ThemeVariant Variant { get; }

    /// <summary>
    /// Gets the theme's colours.
    /// </summary>
    public Palette Palette { get; }

    /// <summary>
    /// Gets the group the picker shows the theme in: <see cref="ThemeGroups.Retro"/>, <see cref="ThemeGroups.Modern"/>,
    /// <see cref="ThemeGroups.Accessible"/> or <see cref="ThemeGroups.Yours"/> (UI style guide section 9).
    /// </summary>
    public string Group { get; init; } = ThemeGroups.Modern;

    /// <summary>
    /// Gets a value indicating whether this is a light theme (listed under Light in the picker).
    /// </summary>
    public bool IsLight
    {
        get
        {
            ThemeVariant? v = Variant;
            while (v != null)
            {
                if (v == ThemeVariant.Light)
                    return true;
                if (v == ThemeVariant.Dark)
                    return false;
                v = v.InheritVariant;
            }

            return false;
        }
    }
}

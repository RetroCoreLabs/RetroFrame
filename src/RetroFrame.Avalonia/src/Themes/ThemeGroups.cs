//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The groups the theme picker shows its tiles in, in this order (UI style guide section 9, Ronny 2026-12-04).
/// </summary>
public static class ThemeGroups
{
    /// <summary>
    /// Themes taken from real machines and screens of the past.
    /// </summary>
    public const string Retro = "Retro";

    /// <summary>
    /// Themes in today's style.
    /// </summary>
    public const string Modern = "Modern";

    /// <summary>
    /// Themes made for people who need the strongest contrast.
    /// </summary>
    public const string Accessible = "Accessible";

    /// <summary>
    /// Themes the user made; a new one lands here unless the user puts it in another group.
    /// </summary>
    public const string Yours = "Your themes";

    /// <summary>
    /// Gets every group in the order the picker shows them.
    /// </summary>
    public static string[] All { get; } = new string[] { Retro, Modern, Accessible, Yours };
}

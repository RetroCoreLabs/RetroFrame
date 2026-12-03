//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// What happened to a user theme (<see cref="ThemeManager.UserThemeChanged"/>).
/// </summary>
public enum UserThemeChange
{
    /// <summary>
    /// A new theme was made.
    /// </summary>
    Created,

    /// <summary>
    /// A colour or its name changed.
    /// </summary>
    Changed,

    /// <summary>
    /// The theme was deleted.
    /// </summary>
    Deleted,
}

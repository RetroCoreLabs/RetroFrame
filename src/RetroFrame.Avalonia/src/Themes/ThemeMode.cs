//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// Which of the two chosen themes is in use: the light one, the dark one, or whichever matches Windows.
/// </summary>
/// <remarks>
/// The three mode buttons at the top of the theme picker (UI style guide section 9).
/// </remarks>
public enum ThemeMode
{
    /// <summary>
    /// Always the chosen light theme.
    /// </summary>
    Light,

    /// <summary>
    /// Always the chosen dark theme.
    /// </summary>
    Dark,

    /// <summary>
    /// The chosen light theme while Windows is light, the chosen dark theme while it is dark. The first-run choice.
    /// </summary>
    FollowWindows,
}

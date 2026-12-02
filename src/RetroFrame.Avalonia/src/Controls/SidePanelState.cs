//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The three states of the side panel (UI style guide section 2).
/// </summary>
public enum SidePanelState
{
    /// <summary>
    /// Open, 240 wide: names, status dots, group headings.
    /// </summary>
    Open,

    /// <summary>
    /// A narrow strip, 48 wide: a short badge per item; hover shows the full name.
    /// </summary>
    Narrow,

    /// <summary>
    /// Hidden: nothing; the bottom row carries the summary.
    /// </summary>
    Hidden,
}

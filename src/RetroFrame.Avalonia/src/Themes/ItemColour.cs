//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The colours an item icon can have. Green, amber and red are left out: they mean status (on, warning, fault).
/// </summary>
public enum ItemColour
{
    /// <summary>
    /// No item colour: the icon is drawn in the normal text colour.
    /// </summary>
    None,

    /// <summary>
    /// Blue.
    /// </summary>
    Blue,

    /// <summary>
    /// Teal, on the blue side so it is not taken for the green of "on".
    /// </summary>
    Teal,

    /// <summary>
    /// Indigo.
    /// </summary>
    Indigo,

    /// <summary>
    /// Violet.
    /// </summary>
    Violet,

    /// <summary>
    /// Magenta.
    /// </summary>
    Magenta,

    /// <summary>
    /// Pink, on the purple side so it is not taken for the red of "fault".
    /// </summary>
    Pink,

    /// <summary>
    /// Slate grey.
    /// </summary>
    Slate,
}

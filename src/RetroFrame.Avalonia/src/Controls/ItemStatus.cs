//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The state an item's status dot shows.
/// </summary>
public enum ItemStatus
{
    /// <summary>
    /// No dot.
    /// </summary>
    None,

    /// <summary>
    /// Off: a dim dot.
    /// </summary>
    Off,

    /// <summary>
    /// On or running.
    /// </summary>
    On,

    /// <summary>
    /// Needs attention.
    /// </summary>
    Warning,

    /// <summary>
    /// Failed.
    /// </summary>
    Fault,
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// What a blocking window from <see cref="Dialogs"/> is about; it gives the icon and its colour.
/// </summary>
public enum DialogKind
{
    /// <summary>
    /// A question that needs care, or a stop: the warning sign in the warning colour.
    /// </summary>
    Question,

    /// <summary>
    /// Something that cannot be undone, such as a delete: the bin in the fault colour; the main button is a danger
    /// button.
    /// </summary>
    Delete,

    /// <summary>
    /// Something failed: the error sign in the fault colour.
    /// </summary>
    Error,

    /// <summary>
    /// For the user's information: the information sign in the accent colour.
    /// </summary>
    Information,
}

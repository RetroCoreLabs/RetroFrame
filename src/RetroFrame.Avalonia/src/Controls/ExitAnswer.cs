//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The answer to "Save changes before closing?" (<see cref="Dialogs.AskSaveBeforeClosingAsync"/>).
/// </summary>
public enum ExitAnswer
{
    /// <summary>
    /// Nothing is closed.
    /// </summary>
    Cancel,

    /// <summary>
    /// Save, then close.
    /// </summary>
    Save,

    /// <summary>
    /// Close without saving.
    /// </summary>
    DontSave,
}

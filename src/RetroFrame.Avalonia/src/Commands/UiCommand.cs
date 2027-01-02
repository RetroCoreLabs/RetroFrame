//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Commands;

/// <summary>
/// One named window action.
/// </summary>
/// <param name="Name">
/// The name, ui.thing.verb.
/// </param>
/// <param name="Description">
/// What it does, in plain words; also the text an MCP client reads.
/// </param>
/// <param name="ArgumentName">
/// The name of its one argument, or null when it takes none.
/// </param>
/// <param name="ArgumentHelp">
/// What the argument is, or null.
/// </param>
/// <param name="Run">
/// Does it.
/// </param>
public sealed record UiCommand(string Name, string Description, string? ArgumentName, string? ArgumentHelp, UiCommands.UiAction Run);

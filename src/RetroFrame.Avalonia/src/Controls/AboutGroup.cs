//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// A group of entries on an <see cref="AboutPage"/>, under a heading of its own.
/// </summary>
/// <param name="Title">
/// The heading: "Thanks to", "Licence".
/// </param>
/// <param name="Lines">
/// The entries, in the order shown.
/// </param>
public sealed record AboutGroup(string Title, IReadOnlyList<AboutLine> Lines);

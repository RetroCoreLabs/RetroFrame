//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One entry in a group of an <see cref="AboutPage"/>.
/// </summary>
/// <param name="Title">
/// The name of the thing: a work that is credited, or what a number counts.
/// </param>
/// <param name="Text">
/// What there is to say about it; null for nothing.
/// </param>
/// <param name="Link">
/// Its page on the web, shown as a link; null for none.
/// </param>
public sealed record AboutLine(string Title, string? Text = null, Uri? Link = null);

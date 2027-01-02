//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia.Metadata;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One section of a <see cref="SettingsTab"/>: its name in the list on the left and what it shows on the right.
/// </summary>
public sealed class SettingsSection
{
    /// <summary>
    /// Gets or sets the name in the list of sections.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets what the section shows.
    /// </summary>
    [Content]
    public object? Content { get; set; }

    /// <summary>
    /// Gets or sets whether the section takes the whole page, in width and height, and scrolls by itself: a list or a
    /// table. Off, the section is a column of settings that the page scrolls.
    /// </summary>
    public bool Fill { get; set; }

    /// <inheritdoc/>
    public override string ToString() => Title;
}

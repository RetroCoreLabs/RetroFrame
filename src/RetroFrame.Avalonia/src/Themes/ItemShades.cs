//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// One theme's shade of every item colour, as #RRGGBB text.
/// </summary>
/// <remarks>
/// The defaults read on the dark themes. A theme with a light or a very strong background sets its own.
/// </remarks>
public sealed class ItemShades
{
    /// <summary>
    /// Gets or sets the shade of blue.
    /// </summary>
    public string Blue { get; set; } = "#82C0FF";

    /// <summary>
    /// Gets or sets the shade of teal.
    /// </summary>
    public string Teal { get; set; } = "#62D3DE";

    /// <summary>
    /// Gets or sets the shade of indigo.
    /// </summary>
    public string Indigo { get; set; } = "#A9B4FF";

    /// <summary>
    /// Gets or sets the shade of violet.
    /// </summary>
    public string Violet { get; set; } = "#C6A8FF";

    /// <summary>
    /// Gets or sets the shade of magenta.
    /// </summary>
    public string Magenta { get; set; } = "#E6A0EE";

    /// <summary>
    /// Gets or sets the shade of pink.
    /// </summary>
    public string Pink { get; set; } = "#FF9FD0";

    /// <summary>
    /// Gets or sets the shade of slate.
    /// </summary>
    public string Slate { get; set; } = "#BCC4CE";
}

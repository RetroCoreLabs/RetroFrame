//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The colours of one theme, one per role in the UI style guide (section 9).
/// </summary>
/// <remarks>
/// Every colour in a Retro app comes from one of these roles, through the brush keys in <see cref="ThemeKeys"/>.
/// The colours are written as #RRGGBB text so a theme reads like a colour table. A role left empty is worked out
/// from the others when the theme is built (see <see cref="ThemeManager"/>).
/// </remarks>
public sealed class Palette
{
    /// <summary>
    /// Gets or sets the window background.
    /// </summary>
    public string Window { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the background of panels, cards, the title row and the bottom row.
    /// </summary>
    public string Panel { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the background of input boxes and other raised surfaces.
    /// </summary>
    public string Raised { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the colour of lines and borders.
    /// </summary>
    public string Line { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the colour of strong lines, such as the border of a focused box.
    /// </summary>
    public string LineStrong { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the accent: the main button, the selected item, the active tab and an "on" status light.
    /// </summary>
    public string Accent { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the main text colour.
    /// </summary>
    public string Text { get; set; } = "#FFFFFF";

    /// <summary>
    /// Gets or sets the secondary text colour.
    /// </summary>
    public string TextSecondary { get; set; } = "#FFFFFF";

    /// <summary>
    /// Gets or sets the colour of muted text and labels; empty means the same as <see cref="TextSecondary"/>.
    /// </summary>
    public string TextMuted { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the colour of a status light that is off; empty means the same as <see cref="LineStrong"/>.
    /// </summary>
    /// <remarks>
    /// The one colour allowed below the 4.5:1 contrast rule: it is meant to look dim, and the light's tooltip
    /// says its state in words.
    /// </remarks>
    public string Dim { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the fill of the selected item.
    /// </summary>
    public string Selected { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the fill of the item under the mouse.
    /// </summary>
    public string Hover { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the side panel background.
    /// </summary>
    public string SidePanel { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the colour of the lines inside the side panel.
    /// </summary>
    public string SidePanelLine { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the background of a warning strip.
    /// </summary>
    public string WarningBackground { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the warning colour: borders, a warning status light.
    /// </summary>
    public string Warning { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the background of a success strip.
    /// </summary>
    public string SuccessBackground { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the success colour.
    /// </summary>
    public string Success { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the background of the red error strip.
    /// </summary>
    public string FaultBackground { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the fault colour: borders, the danger button, a fault status light.
    /// </summary>
    public string Fault { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the colour of text on the error strip.
    /// </summary>
    public string FaultText { get; set; } = "#FFFFFF";

    /// <summary>
    /// Gets or sets the background behind a terminal or a machine screen; empty means #0C0E10.
    /// </summary>
    public string Screen { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets this theme's shade of every item colour (the icon tiles).
    /// </summary>
    public ItemShades Items { get; set; } = new ItemShades();
}

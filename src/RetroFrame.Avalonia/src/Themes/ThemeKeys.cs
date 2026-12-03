//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The names of the theme brushes every Retro app uses, one per colour role (UI style guide section 9).
/// </summary>
/// <remarks>
/// In XAML write <c>{DynamicResource UiTextBrush}</c>; in code look the brush up by one of these names. Never a
/// fixed colour: a <c>DynamicResource</c> follows a theme change, a colour copied once does not.
/// </remarks>
public static class ThemeKeys
{
    /// <summary>
    /// The window background.
    /// </summary>
    public const string Window = "UiWindowBrush";

    /// <summary>
    /// Panels, cards, the title row and the bottom row.
    /// </summary>
    public const string Panel = "UiPanelBrush";

    /// <summary>
    /// Input boxes and other raised surfaces.
    /// </summary>
    public const string Raised = "UiRaisedBrush";

    /// <summary>
    /// Lines and borders.
    /// </summary>
    public const string Line = "UiLineBrush";

    /// <summary>
    /// Strong lines, such as the border of a focused box.
    /// </summary>
    public const string LineStrong = "UiLineStrongBrush";

    /// <summary>
    /// The accent colour.
    /// </summary>
    public const string Accent = "UiAccentBrush";

    /// <summary>
    /// The accent under the mouse.
    /// </summary>
    public const string AccentHover = "UiAccentHoverBrush";

    /// <summary>
    /// The accent while pressed.
    /// </summary>
    public const string AccentPressed = "UiAccentPressedBrush";

    /// <summary>
    /// Text on an accent background, black or white, whichever reads better.
    /// </summary>
    public const string OnAccent = "UiOnAccentBrush";

    /// <summary>
    /// Main text.
    /// </summary>
    public const string Text = "UiTextBrush";

    /// <summary>
    /// Secondary text.
    /// </summary>
    public const string TextSecondary = "UiTextSecondaryBrush";

    /// <summary>
    /// Muted text and labels.
    /// </summary>
    public const string TextMuted = "UiTextMutedBrush";

    /// <summary>
    /// A status light that is off.
    /// </summary>
    public const string Dim = "UiDimBrush";

    /// <summary>
    /// The selected item.
    /// </summary>
    public const string Selected = "UiSelectedBrush";

    /// <summary>
    /// The item under the mouse.
    /// </summary>
    public const string Hover = "UiHoverBrush";

    /// <summary>
    /// The side panel background.
    /// </summary>
    public const string SidePanel = "UiSidePanelBrush";

    /// <summary>
    /// Lines inside the side panel.
    /// </summary>
    public const string SidePanelLine = "UiSidePanelLineBrush";

    /// <summary>
    /// The warning colour.
    /// </summary>
    public const string Warning = "UiWarningBrush";

    /// <summary>
    /// The background of a warning strip.
    /// </summary>
    public const string WarningBackground = "UiWarningBackgroundBrush";

    /// <summary>
    /// The success colour.
    /// </summary>
    public const string Success = "UiSuccessBrush";

    /// <summary>
    /// The background of a success strip.
    /// </summary>
    public const string SuccessBackground = "UiSuccessBackgroundBrush";

    /// <summary>
    /// The fault colour: the danger button and a fault status light.
    /// </summary>
    public const string Fault = "UiFaultBrush";

    /// <summary>
    /// The background of the red error strip.
    /// </summary>
    public const string FaultBackground = "UiFaultBackgroundBrush";

    /// <summary>
    /// Text on the red error strip.
    /// </summary>
    public const string FaultText = "UiFaultTextBrush";

    /// <summary>
    /// Text on a fault background (the danger button), black or white, whichever reads better.
    /// </summary>
    public const string OnFault = "UiOnFaultBrush";

    /// <summary>
    /// The fill of a danger button: the theme's fault red, darkened just enough for white text to read (contrast 4.5).
    /// </summary>
    /// <remarks>
    /// Some dark themes have a light fault red, which is right for a dot or an icon on a dark panel but took black text
    /// on a button and looked pale pink (RetroTerm, 2026-12-03). The button has its own fill instead.
    /// </remarks>
    public const string Danger = "UiDangerBrush";

    /// <summary>
    /// Text on a danger button: always white.
    /// </summary>
    public const string OnDanger = "UiOnDangerBrush";

    /// <summary>
    /// The background behind a terminal or a machine screen.
    /// </summary>
    public const string Screen = "UiScreenBrush";

    /// <summary>
    /// Every key above, for code that must check or copy all of them.
    /// </summary>
    public static readonly string[] All =
    {
        Window, Panel, Raised, Line, LineStrong, Accent, AccentHover, AccentPressed, OnAccent, Text, TextSecondary,
        TextMuted, Dim, Selected, Hover, SidePanel, SidePanelLine, Warning, WarningBackground, Success,
        SuccessBackground, Fault, FaultBackground, FaultText, OnFault, Danger, OnDanger, Screen,
        "UiItemBlueBrush", "UiItemBlueTileBrush",
        "UiItemTealBrush", "UiItemTealTileBrush",
        "UiItemIndigoBrush", "UiItemIndigoTileBrush",
        "UiItemVioletBrush", "UiItemVioletTileBrush",
        "UiItemMagentaBrush", "UiItemMagentaTileBrush",
        "UiItemPinkBrush", "UiItemPinkTileBrush",
        "UiItemSlateBrush", "UiItemSlateTileBrush",
    };

    /// <summary>
    /// Gets the name of the brush an item colour's icon is drawn with.
    /// </summary>
    /// <param name="colour">
    /// The item colour.
    /// </param>
    /// <returns>
    /// For example <c>UiItemBlueBrush</c>; the text brush for <see cref="ItemColour.None"/>.
    /// </returns>
    public static string Item(ItemColour colour) => colour == ItemColour.None ? Text : "UiItem" + colour + "Brush";

    /// <summary>
    /// Gets the name of the brush behind an item colour's icon: the same colour at about 15%.
    /// </summary>
    /// <param name="colour">
    /// The item colour, not <see cref="ItemColour.None"/>.
    /// </param>
    /// <returns>
    /// For example <c>UiItemBlueTileBrush</c>.
    /// </returns>
    public static string ItemTile(ItemColour colour) => "UiItem" + colour + "TileBrush";
}

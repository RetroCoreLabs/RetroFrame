//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using RetroFrame.Avalonia.Controls;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The fixed colour and icon of every kind of thing (UI style guide section 9, item colours).
/// </summary>
/// <remarks>
/// A colour may be used by two kinds that never stand in the same app's list; the icon and the name tell items
/// apart, colour is never the only way.
/// </remarks>
public static class ItemKinds
{
    /// <summary>
    /// Gets the colour of a kind.
    /// </summary>
    /// <param name="kind">
    /// The kind of thing.
    /// </param>
    /// <returns>
    /// Its colour; <see cref="ItemColour.None"/> for no kind.
    /// </returns>
    public static ItemColour Colour(ItemKind kind) => kind switch
    {
        ItemKind.Tnfs => ItemColour.Blue,
        ItemKind.Econet => ItemColour.Violet,
        ItemKind.DriveWire => ItemColour.Magenta,
        ItemKind.XmsgHub => ItemColour.Indigo,
        ItemKind.XmsgNode => ItemColour.Teal,
        ItemKind.CosmosFileServer => ItemColour.Pink,
        ItemKind.DialUp => ItemColour.Slate,
        ItemKind.Drive => ItemColour.Slate,
        ItemKind.UserFolder => ItemColour.Blue,
        ItemKind.Mount => ItemColour.Violet,
        ItemKind.Server => ItemColour.Teal,
        // RetroTerm's terminal connections; Telnet, SSH and the gateway in the hues of their
        // protocol badges in RetroTerm's Manage Connections (teal, blue, violet).
        ItemKind.Telnet => ItemColour.Teal,
        ItemKind.Ssh => ItemColour.Blue,
        ItemKind.RawTcp => ItemColour.Magenta,
        ItemKind.Serial => ItemColour.Slate,
        ItemKind.Ibm3270 => ItemColour.Indigo,
        ItemKind.Gateway => ItemColour.Violet,
        _ => ItemColour.None,
    };

    /// <summary>
    /// Gets the icon of a kind.
    /// </summary>
    /// <param name="kind">
    /// The kind of thing.
    /// </param>
    /// <returns>
    /// The path data of its icon in <see cref="LineIcons"/>; empty for no kind.
    /// </returns>
    public static string Icon(ItemKind kind) => kind switch
    {
        ItemKind.Tnfs => LineIcons.Tnfs,
        ItemKind.Econet => LineIcons.Network,
        ItemKind.DriveWire => LineIcons.Plug,
        ItemKind.XmsgHub => LineIcons.Hub,
        ItemKind.XmsgNode => LineIcons.Screen,
        ItemKind.CosmosFileServer => LineIcons.FileServer,
        ItemKind.DialUp => LineIcons.Phone,
        ItemKind.Drive => LineIcons.Drive,
        ItemKind.UserFolder => LineIcons.Folder,
        ItemKind.Mount => LineIcons.Mount,
        ItemKind.Server => LineIcons.Volumes,
        ItemKind.Telnet => LineIcons.Prompt,
        ItemKind.Ssh => LineIcons.Key,
        ItemKind.RawTcp => LineIcons.Arrows,
        ItemKind.Serial => LineIcons.SerialPort,
        ItemKind.Ibm3270 => LineIcons.BlockTerminal,
        ItemKind.Gateway => LineIcons.Gateway,
        _ => string.Empty,
    };
}

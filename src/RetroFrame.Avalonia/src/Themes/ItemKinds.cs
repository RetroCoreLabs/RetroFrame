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
        _ => string.Empty,
    };
}

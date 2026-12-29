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
        // RetroCore's machine families (Ronny, 2026-12-03): nine icons on seven colours, so the terminal shares the
        // workstation's teal and "other" shares the minicomputer's slate; the icon tells them apart.
        ItemKind.HomeComputer => ItemColour.Blue,
        ItemKind.PersonalComputer => ItemColour.Indigo,
        ItemKind.Mac => ItemColour.Pink,
        ItemKind.Workstation => ItemColour.Teal,
        ItemKind.Minicomputer => ItemColour.Slate,
        ItemKind.Mainframe => ItemColour.Violet,
        ItemKind.Terminal => ItemColour.Teal,
        ItemKind.GamesConsole => ItemColour.Magenta,
        ItemKind.OtherMachine => ItemColour.Slate,
        // Disks and the files on them. Folders are UserFolder, blue.
        ItemKind.FloppyDisk => ItemColour.Violet,
        ItemKind.HardDisk => ItemColour.Indigo,
        ItemKind.ProgramFile => ItemColour.Magenta,
        ItemKind.TextFile => ItemColour.Teal,
        ItemKind.PictureFile => ItemColour.Pink,
        ItemKind.SoundFile => ItemColour.Violet,
        ItemKind.ArchiveFile => ItemColour.Indigo,
        ItemKind.OtherFile => ItemColour.Slate,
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
        ItemKind.HomeComputer => LineIcons.HomeComputer,
        ItemKind.PersonalComputer => LineIcons.PersonalComputer,
        ItemKind.Mac => LineIcons.CompactMac,
        ItemKind.Workstation => LineIcons.Workstation,
        ItemKind.Minicomputer => LineIcons.Minicomputer,
        ItemKind.Mainframe => LineIcons.Mainframe,
        ItemKind.Terminal => LineIcons.Terminal,
        ItemKind.GamesConsole => LineIcons.Gamepad,
        ItemKind.OtherMachine => LineIcons.Chip,
        ItemKind.FloppyDisk => LineIcons.Floppy,
        ItemKind.HardDisk => LineIcons.HardDisk,
        ItemKind.ProgramFile => LineIcons.ProgramPage,
        ItemKind.TextFile => LineIcons.TextPage,
        ItemKind.PictureFile => LineIcons.Picture,
        ItemKind.SoundFile => LineIcons.Note,
        ItemKind.ArchiveFile => LineIcons.Box,
        ItemKind.OtherFile => LineIcons.Page,
        _ => string.Empty,
    };
}

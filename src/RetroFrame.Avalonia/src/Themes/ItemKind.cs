//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The kinds of thing a list shows. Each kind has one fixed colour and one icon, the same in every app.
/// </summary>
/// <remarks>
/// See <see cref="ItemKinds"/> for the colour and the icon of a kind.
/// </remarks>
public enum ItemKind
{
    /// <summary>
    /// No kind: the icon is the one given, in the normal text colour.
    /// </summary>
    None,

    /// <summary>
    /// The TNFS file server.
    /// </summary>
    Tnfs,

    /// <summary>
    /// The Econet server.
    /// </summary>
    Econet,

    /// <summary>
    /// The DriveWire server.
    /// </summary>
    DriveWire,

    /// <summary>
    /// The XMSG hub.
    /// </summary>
    XmsgHub,

    /// <summary>
    /// The XMSG node.
    /// </summary>
    XmsgNode,

    /// <summary>
    /// The COSMOS file server.
    /// </summary>
    CosmosFileServer,

    /// <summary>
    /// The dial-up server.
    /// </summary>
    DialUp,

    /// <summary>
    /// A drive of this computer.
    /// </summary>
    Drive,

    /// <summary>
    /// One of the user's own folders.
    /// </summary>
    UserFolder,

    /// <summary>
    /// A mounted disk image.
    /// </summary>
    Mount,

    /// <summary>
    /// A saved server connection.
    /// </summary>
    Server,

    /// <summary>
    /// A Telnet terminal connection (RetroTerm).
    /// </summary>
    Telnet,

    /// <summary>
    /// An SSH terminal connection (RetroTerm).
    /// </summary>
    Ssh,

    /// <summary>
    /// A plain TCP terminal connection, with no protocol of its own (RetroTerm).
    /// </summary>
    RawTcp,

    /// <summary>
    /// A terminal on a serial port (RetroTerm).
    /// </summary>
    Serial,

    /// <summary>
    /// An IBM 3270 terminal over TN3270 (RetroTerm).
    /// </summary>
    Ibm3270,

    /// <summary>
    /// A terminal reached through the ND-100 gateway (RetroTerm).
    /// </summary>
    Gateway,

    /// <summary>
    /// A home computer (BBC Micro, ZX Spectrum, C64) (RetroCore).
    /// </summary>
    HomeComputer,

    /// <summary>
    /// A personal computer (IBM PC/XT, PC/AT) (RetroCore).
    /// </summary>
    PersonalComputer,

    /// <summary>
    /// An Apple Macintosh (RetroCore).
    /// </summary>
    Mac,

    /// <summary>
    /// A workstation (Sun) (RetroCore).
    /// </summary>
    Workstation,

    /// <summary>
    /// A minicomputer (Norsk Data) (RetroCore).
    /// </summary>
    Minicomputer,

    /// <summary>
    /// A mainframe (IBM) (RetroCore).
    /// </summary>
    Mainframe,

    /// <summary>
    /// A terminal (RetroCore).
    /// </summary>
    Terminal,

    /// <summary>
    /// A games console (RetroCore).
    /// </summary>
    GamesConsole,

    /// <summary>
    /// A machine of no other family (RetroCore).
    /// </summary>
    OtherMachine,

    /// <summary>
    /// A floppy disk, or an image of one.
    /// </summary>
    FloppyDisk,

    /// <summary>
    /// A hard disk, or an image of one.
    /// </summary>
    HardDisk,

    /// <summary>
    /// A program or a part of one, in a list of files.
    /// </summary>
    ProgramFile,

    /// <summary>
    /// A text, in a list of files.
    /// </summary>
    TextFile,

    /// <summary>
    /// A picture or an icon, in a list of files.
    /// </summary>
    PictureFile,

    /// <summary>
    /// Music or a sound, in a list of files.
    /// </summary>
    SoundFile,

    /// <summary>
    /// A packed file with others in it, in a list of files.
    /// </summary>
    ArchiveFile,

    /// <summary>
    /// Any other file, in a list of files.
    /// </summary>
    OtherFile,
}

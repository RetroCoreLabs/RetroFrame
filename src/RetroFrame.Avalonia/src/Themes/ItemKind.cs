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
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// What a blocking window asks: see <see cref="Dialogs.AskAsync"/>.
/// </summary>
public sealed class DialogRequest
{
    /// <summary>
    /// Gets or sets the app's name, the window's title.
    /// </summary>
    public string AppName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets what it is about, which gives the icon.
    /// </summary>
    public DialogKind Kind { get; set; }

    /// <summary>
    /// Gets or sets the question or statement, short: "Delete the user anna?".
    /// </summary>
    public string Heading { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets one plain sentence under it: what happens, and what it costs.
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// Gets or sets the things it names, shown in a box, one line each; null for none. Give all of them: a long list
    /// scrolls.
    /// </summary>
    public IReadOnlyList<string>? Items { get; set; }

    /// <summary>
    /// Gets or sets the words of the buttons that act, main action first ("Delete", "Keep" is the way out).
    /// </summary>
    public IReadOnlyList<string> Buttons { get; set; } = System.Array.Empty<string>();

    /// <summary>
    /// Gets or sets the way out, pressed by Esc and the window's X: "Cancel" when nothing has happened yet, "Close"
    /// when there is nothing to decide; null for none (then the X closes it with no answer).
    /// </summary>
    public string? Cancel { get; set; } = "Cancel";

    /// <summary>
    /// Gets or sets a block of fixed-width text shown in a box under the sentence, such as an SSH host key's
    /// fingerprint; null for none. It can be selected and copied.
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Gets or sets the words of the button Enter presses; null is the main action (the first button). Set it to the
    /// way out, or another safe button, where the main action must not happen by accident (RetroTerm: replacing a
    /// file, starting OPCOM, an unknown SSH host key).
    /// </summary>
    public string? EnterButton { get; set; }

    /// <summary>
    /// Gets or sets the text a text box starts with, for a question that asks for a name; null shows no text box. The
    /// text starts selected, and the main button waits until something is typed.
    /// </summary>
    public string? Input { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the main button is a danger button (stop a machine, overwrite); a
    /// delete always is.
    /// </summary>
    public bool Danger { get; set; }
}

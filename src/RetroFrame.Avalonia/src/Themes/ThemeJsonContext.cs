//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// The JSON reading and writing code for the theme files, made by the compiler when RetroFrame is built.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ThemeManager"/> reads and writes three shapes of JSON: a user theme file, a palette (to copy one),
/// and an app's own colour file (a table of role name to #RRGGBB text). Without this class the JSON library
/// finds the properties of those shapes while the program runs, through reflection. An app that runs in a web
/// browser has the code nothing uses stripped out of its libraries, and the stripping step cannot see what
/// reflection will ask for: a property could be gone and its value silently not read.
/// </para>
/// <para>
/// With this class the compiler writes that code ahead of time, for exactly the types named below, so nothing is
/// looked up while the program runs. The files come out the same: indented, the properties in the order they are
/// declared, a value that is not set written as null.
/// </para>
/// </remarks>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(ThemeManager.UserThemeFile))]
[JsonSerializable(typeof(Palette))]
internal sealed partial class ThemeJsonContext : JsonSerializerContext
{
}

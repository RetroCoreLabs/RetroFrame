//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using RetroFrame.Storage;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One folder in the list of the Storage page.
/// </summary>
/// <param name="Name">
/// What the folder is called on the page.
/// </param>
/// <param name="Where">
/// Gives its path. It is asked again after the data folder has moved, so it must not keep an old path.
/// </param>
public sealed record StorageFolder(string Name, StorageFolder.Locate Where)
{
    /// <summary>
    /// Gives the path of a folder.
    /// </summary>
    /// <param name="folders">
    /// The app's folders, as they are now.
    /// </param>
    /// <returns>
    /// The full path.
    /// </returns>
    public delegate string Locate(AppFolders folders);
}

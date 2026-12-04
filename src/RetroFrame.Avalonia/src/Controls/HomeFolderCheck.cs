//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using RetroFrame.Avalonia.Storage;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The question every app asks at start when its moved home folder is not there (UI style guide section 17), before
/// any of its own windows exist and before anything is read from the home folder.
/// </summary>
public static class HomeFolderCheck
{
    /// <summary>
    /// The button that looks again, after the drive was plugged back in.
    /// </summary>
    public const string TryAgainButton = "Try again";

    /// <summary>
    /// The button that opens a folder picker.
    /// </summary>
    public const string ChooseButton = "Choose folder...";

    /// <summary>
    /// The button that goes back to the default home folder.
    /// </summary>
    public const string DefaultButton = "Use the default folder";

    /// <summary>
    /// The way out: the app ends.
    /// </summary>
    public const string QuitButton = "Quit";

    /// <summary>
    /// Asks for a folder.
    /// </summary>
    /// <param name="title">
    /// The picker's title.
    /// </param>
    /// <returns>
    /// The chosen folder's full path; null when none was chosen.
    /// </returns>
    public delegate Task<string?> FolderPicker(string title);

    /// <summary>
    /// Makes sure the home folder is there: asks until it is (a folder chosen and checked, or the default), or the user
    /// quits. Does nothing when the home folder is fine.
    /// </summary>
    /// <remarks>
    /// Call it at start, before the theme and the main window read anything from the home folder; quit when it returns
    /// false. Then call <see cref="AppFolders.Create"/>. A chosen folder that is not this app's says why, and the
    /// question comes again.
    /// </remarks>
    /// <param name="folders">
    /// The app's folders.
    /// </param>
    /// <param name="pick">
    /// Asks for a folder; null uses the system's folder picker. A test passes its own.
    /// </param>
    /// <returns>
    /// True when the home folder is there now; false when the user quit.
    /// </returns>
    public static async Task<bool> ResolveMissingHomeAsync(AppFolders folders, FolderPicker? pick = null)
    {
        string? problem = null;
        while (folders.State == HomeState.Missing)
        {
            string text = "The folder " + folders.Home + " is not there. A drive may be unplugged or have a new letter."
                + " Plug it in and try again, choose where the folder is now, or start again in the default folder " + folders.DefaultHome + "."
                + (problem != null ? " " + problem : string.Empty);
            string? answer = await Dialogs.AskOnScreenAsync(new DialogRequest
            {
                AppName = folders.AppName,
                Kind = DialogKind.Question,
                Heading = "The " + folders.AppName + " folder is missing",
                Text = text,
                Buttons = new[] { TryAgainButton, ChooseButton, DefaultButton },
                Cancel = QuitButton,
            });
            if (answer == null)
                return false;
            if (answer == TryAgainButton)
            {
                problem = folders.LookAgain() ? null : "It is still not there.";
                continue;
            }

            if (answer == DefaultButton)
            {
                folders.UseDefaultHome();
                return true;
            }

            string? chosen = await (pick ?? SystemPicker)("Where is the " + folders.AppName + " folder?");
            problem = chosen == null ? null : folders.UseHome(chosen);
        }

        return true;
    }

    // The system's folder picker needs a window to belong to, and none exists yet: a small borderless window in the
    // middle of the screen carries it and closes with it.
    private static async Task<string?> SystemPicker(string title)
    {
        Window carrier = new Window
        {
            Width = 1,
            Height = 1,
            WindowDecorations = WindowDecorations.None,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        carrier.Show();
        try
        {
            IReadOnlyList<IStorageFolder> picked = await carrier.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title, AllowMultiple = false });
            return picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        }
        finally
        {
            carrier.Close();
        }
    }
}

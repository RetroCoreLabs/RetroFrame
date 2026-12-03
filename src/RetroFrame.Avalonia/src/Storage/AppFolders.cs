//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;

namespace RetroFrame.Avalonia.Storage;

/// <summary>
/// The two folders every Retro app keeps its files in (UI style guide section 17).
/// </summary>
/// <remarks>
/// <para><b>Where</b></para>
/// Places:
///  - Documents, then the app's name: settings and themes, the files a person may want to see, copy or back up.
///  - the local application data folder, then the app's name: data, logs and caches.
/// The roaming application data folder is no longer used; <see cref="CopyOld"/> brings files over from it once.
/// <para><b>Tests</b></para>
/// A test gives its own three folders to the constructor, so it never touches the real ones.
/// </remarks>
public sealed class AppFolders
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppFolders"/> class with given roots; a test passes its own.
    /// </summary>
    /// <param name="appName">
    /// The app's name, the folder under each root: "RetroCommander".
    /// </param>
    /// <param name="documentsRoot">
    /// Where the settings folder goes, normally Documents.
    /// </param>
    /// <param name="localRoot">
    /// Where the data folder goes, normally the local application data folder.
    /// </param>
    /// <param name="oldRoot">
    /// Where the app kept its files before, normally the roaming application data folder; null when there is none.
    /// </param>
    public AppFolders(string appName, string documentsRoot, string localRoot, string? oldRoot)
    {
        if (string.IsNullOrWhiteSpace(appName) || appName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("The app name must be a plain folder name.", nameof(appName));
        AppName = appName;
        Settings = Path.Combine(documentsRoot, appName);
        Data = Path.Combine(localRoot, appName);
        Old = oldRoot != null ? Path.Combine(oldRoot, appName) : null;
    }

    /// <summary>
    /// Gets the app's name.
    /// </summary>
    public string AppName { get; }

    /// <summary>
    /// Gets the settings folder: Documents, then the app's name.
    /// </summary>
    public string Settings { get; }

    /// <summary>
    /// Gets the themes folder inside the settings folder: one file per user theme.
    /// </summary>
    public string Themes => Path.Combine(Settings, "Themes");

    /// <summary>
    /// Gets the data folder: the local application data folder, then the app's name.
    /// </summary>
    public string Data { get; }

    /// <summary>
    /// Gets the logs folder inside the data folder.
    /// </summary>
    public string Logs => Path.Combine(Data, "Logs");

    /// <summary>
    /// Gets the cache folder inside the data folder; what is in it may be deleted at any time.
    /// </summary>
    public string Cache => Path.Combine(Data, "Cache");

    /// <summary>
    /// Gets the folder the app used before (roaming application data, then the app's name); null when there is none.
    /// </summary>
    public string? Old { get; }

    /// <summary>
    /// Gives the real folders of this user for an app.
    /// </summary>
    /// <param name="appName">
    /// The app's name: "RetroCommander".
    /// </param>
    /// <returns>
    /// The folders; nothing is made on disk until <see cref="Create"/>.
    /// </returns>
    public static AppFolders For(string appName)
    {
        return new AppFolders(
            appName,
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }

    /// <summary>
    /// Makes the settings, themes, data and logs folders when they are missing.
    /// </summary>
    public void Create()
    {
        Directory.CreateDirectory(Settings);
        Directory.CreateDirectory(Themes);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Logs);
    }

    /// <summary>
    /// Copies a file or a folder from the old place to a new one, once: only when the new place does not have it yet.
    /// The old one is never deleted.
    /// </summary>
    /// <param name="name">
    /// The file or folder name inside <see cref="Old"/>: "ui-settings.json".
    /// </param>
    /// <param name="toFolder">
    /// Where it goes: <see cref="Settings"/> or <see cref="Data"/>.
    /// </param>
    /// <returns>
    /// What happened, for the app to report (the log, or a line in its first window).
    /// </returns>
    public CopyResult CopyOld(string name, string toFolder)
    {
        string to = Path.Combine(toFolder, name);
        if (File.Exists(to) || Directory.Exists(to))
            return new CopyResult(name, CopyOutcome.AlreadyThere, to);
        if (Old == null)
            return new CopyResult(name, CopyOutcome.NoOldFile, to);
        string from = Path.Combine(Old, name);
        if (File.Exists(from))
        {
            Directory.CreateDirectory(toFolder);
            File.Copy(from, to, overwrite: false);
            return new CopyResult(name, CopyOutcome.Copied, to);
        }

        if (Directory.Exists(from))
        {
            CopyFolder(from, to);
            return new CopyResult(name, CopyOutcome.Copied, to);
        }

        return new CopyResult(name, CopyOutcome.NoOldFile, to);
    }

    // A whole folder, every file and subfolder, nothing overwritten (the target did not exist when this started).
    private static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        string[] files = Directory.GetFiles(from);
        for (int i = 0; i < files.Length; i++)
            File.Copy(files[i], Path.Combine(to, Path.GetFileName(files[i])), overwrite: false);
        string[] folders = Directory.GetDirectories(from);
        for (int i = 0; i < folders.Length; i++)
            CopyFolder(folders[i], Path.Combine(to, Path.GetFileName(folders[i])));
    }
}

/// <summary>
/// What <see cref="AppFolders.CopyOld"/> did with one file or folder.
/// </summary>
public enum CopyOutcome
{
    /// <summary>
    /// Copied from the old place; the old one is still there.
    /// </summary>
    Copied,

    /// <summary>
    /// The new place has it already, so nothing was copied.
    /// </summary>
    AlreadyThere,

    /// <summary>
    /// The old place does not have it.
    /// </summary>
    NoOldFile,
}

/// <summary>
/// The result of copying one old file or folder.
/// </summary>
/// <param name="Name">
/// The file or folder name.
/// </param>
/// <param name="Outcome">
/// What happened.
/// </param>
/// <param name="NewPath">
/// Where it is, or would be, in the new place.
/// </param>
public readonly record struct CopyResult(string Name, CopyOutcome Outcome, string NewPath);

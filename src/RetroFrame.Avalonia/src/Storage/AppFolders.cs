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
    private readonly FreeSpaceReader _freeSpace;
    private string? _machines;

    /// <summary>
    /// Reads how many bytes are free where a folder is.
    /// </summary>
    /// <param name="folder">
    /// A folder; it may not exist yet.
    /// </param>
    /// <returns>
    /// The free bytes on its disk.
    /// </returns>
    public delegate long FreeSpaceReader(string folder);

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
    /// <param name="freeSpace">
    /// Reads the free space before a copy; null reads the real disk. A test passes its own to act out a full disk.
    /// </param>
    public AppFolders(string appName, string documentsRoot, string localRoot, string? oldRoot, FreeSpaceReader? freeSpace = null)
    {
        _freeSpace = freeSpace ?? RealFreeSpace;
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
    /// Gets the exports folder inside the settings folder: where File, Export machine saves and File, Import machine
    /// opens by default (UI style guide, backup of machines). It sits in Documents, so exports follow the user through
    /// OneDrive (Ronny, 2026-12-04); the file picker can still choose any other place.
    /// </summary>
    public string Exports => Path.Combine(Settings, "Exports");

    /// <summary>
    /// Gets the machines folder: one folder per machine, holding ALL of that machine's files - ROMs, floppies, hard
    /// disks, tapes and the rest - in the folders the machine's own description names. It starts inside the data folder
    /// and can be moved anywhere with <see cref="UseMachinesFolder"/> (Ronny, 2026-12-04: RetroCore's 33 GB of machines
    /// nearly filled C:). Small settings stay in <see cref="Settings"/>, which follows the user through OneDrive.
    /// </summary>
    public string Machines => _machines ?? DefaultMachines;

    /// <summary>
    /// Gets where the machines folder starts: the data folder, then "Machines".
    /// </summary>
    public string DefaultMachines => Path.Combine(Data, "Machines");

    /// <summary>
    /// Gets a value indicating whether the machines folder was moved away from where it starts.
    /// </summary>
    public bool MachinesMoved => _machines != null;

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
    /// Makes the settings, themes, exports, data, logs and machines folders when they are missing.
    /// </summary>
    public void Create()
    {
        Directory.CreateDirectory(Settings);
        Directory.CreateDirectory(Themes);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Logs);
        Directory.CreateDirectory(Machines);
        Directory.CreateDirectory(Exports);
    }

    /// <summary>
    /// Gives one machine's folder inside <see cref="Machines"/>; the app makes the folders inside it from the machine's
    /// description.
    /// </summary>
    /// <param name="machineName">
    /// The machine's name, as the user sees it; it must be usable as a folder name.
    /// </param>
    /// <returns>
    /// The folder's full path; it is not made here.
    /// </returns>
    public string Machine(string machineName)
    {
        if (string.IsNullOrWhiteSpace(machineName) || machineName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || machineName == "." || machineName == "..")
            throw new ArgumentException("A machine name must be usable as a folder name.", nameof(machineName));
        return Path.Combine(Machines, machineName);
    }

    /// <summary>
    /// Puts the machines folder somewhere else, such as another drive; the app keeps the choice in its settings and
    /// passes it here at every start. Files already in the old place are not moved.
    /// </summary>
    /// <param name="folder">
    /// The folder, a full path; null or empty goes back to where it starts.
    /// </param>
    public void UseMachinesFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            _machines = null;
            return;
        }

        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException("The machines folder must be a full path, such as a folder on another drive.", nameof(folder));
        _machines = Path.GetFullPath(folder);
    }

    /// <summary>
    /// Copies a file or a folder from the old place to a new one, once: only when the new place does not have it yet,
    /// and only when it fits. The old one is never deleted.
    /// </summary>
    /// <remarks>
    /// Before copying, the size of what is copied is measured against the free space at the new place. When it does
    /// not fit, nothing is copied and the result says to keep using the old place; the app says so on screen (RetroCore
    /// had 33 GB of files and 22.6 GB free). The copy goes to a side name first and gets its real name only when it is
    /// complete, so a copy that fails half-way never looks like a finished one; the half is taken away again.
    /// </remarks>
    /// <param name="name">
    /// The file or folder name inside <see cref="Old"/>: "ui-settings.json".
    /// </param>
    /// <param name="toFolder">
    /// Where it goes: <see cref="Settings"/> or <see cref="Data"/>.
    /// </param>
    /// <returns>
    /// What happened and which path the app uses from now on, for it to report (the log, or a line on screen).
    /// </returns>
    public CopyResult CopyOld(string name, string toFolder)
    {
        string to = Path.Combine(toFolder, name);
        if (File.Exists(to) || Directory.Exists(to))
            return new CopyResult(name, CopyOutcome.AlreadyThere, to, to, 0, 0);
        if (Old == null)
            return new CopyResult(name, CopyOutcome.NoOldFile, to, to, 0, 0);
        string from = Path.Combine(Old, name);
        bool file = File.Exists(from);
        if (!file && !Directory.Exists(from))
            return new CopyResult(name, CopyOutcome.NoOldFile, to, to, 0, 0);

        long needed = file ? new FileInfo(from).Length : FolderSize(from);
        long free = _freeSpace(toFolder);
        if (needed > free)
            return new CopyResult(name, CopyOutcome.NotEnoughSpace, to, from, needed, free);

        string side = to + ".copying";
        DeleteSide(side);
        try
        {
            Directory.CreateDirectory(toFolder);
            if (file)
            {
                File.Copy(from, side, overwrite: false);
                File.Move(side, to);
            }
            else
            {
                CopyFolder(from, side);
                Directory.Move(side, to);
            }
        }
        catch (IOException)
        {
            // A full disk or a locked file part-way: the half copy goes, the old place stays in use, and the error is
            // passed on so the app can say what happened.
            DeleteSide(side);
            throw;
        }

        return new CopyResult(name, CopyOutcome.Copied, to, to, needed, free);
    }

    // The real free space on the disk a folder is on (the folder itself may not exist yet).
    private static long RealFreeSpace(string folder)
    {
        string? root = Path.GetPathRoot(Path.GetFullPath(folder));
        return new DriveInfo(string.IsNullOrEmpty(root) ? folder : root).AvailableFreeSpace;
    }

    private static long FolderSize(string folder)
    {
        long size = 0;
        string[] files = Directory.GetFiles(folder);
        for (int i = 0; i < files.Length; i++)
            size += new FileInfo(files[i]).Length;
        string[] folders = Directory.GetDirectories(folder);
        for (int i = 0; i < folders.Length; i++)
            size += FolderSize(folders[i]);
        return size;
    }

    private static void DeleteSide(string side)
    {
        if (File.Exists(side))
            File.Delete(side);
        else if (Directory.Exists(side))
            Directory.Delete(side, recursive: true);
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

    /// <summary>
    /// It does not fit in the free space at the new place, so nothing was copied; the app keeps using the old place
    /// and says so on screen.
    /// </summary>
    NotEnoughSpace,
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
/// <param name="UsePath">
/// Where the app reads and writes it from now on: the new place, or the old one when it did not fit.
/// </param>
/// <param name="Needed">
/// The bytes it takes; 0 when nothing was measured.
/// </param>
/// <param name="Free">
/// The bytes free at the new place when it was measured; 0 when nothing was measured.
/// </param>
public readonly record struct CopyResult(string Name, CopyOutcome Outcome, string NewPath, string UsePath, long Needed, long Free);

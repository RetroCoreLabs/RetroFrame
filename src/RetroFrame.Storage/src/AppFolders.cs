//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace RetroFrame.Storage;

/// <summary>
/// Where every Retro app keeps its files: one fixed folder per app holding a pointer to the data root, and a hidden
/// folder for logs (UI style guide section 17).
/// </summary>
/// <remarks>
/// <para><b>Where</b></para>
/// Places (Ronny, 2026-12-04: "config file in home directory MUST point to wherever I want to have the data, and for
/// now I want it to stay in OneDrive"; written in section 17 the same day):
///  - the fixed folder, the user's folder then the app's name (C:\Users\name\RetroCore: no space, no folder in
///    between). It always exists on the PC and holds the pointer file, data-root.json, naming the data root. With no
///    pointer, the data root is the fixed folder itself. Every app has the same pointer and the same rule.
///  - the data root, <see cref="Home"/>: EVERYTHING the app keeps, laid out as the app lays it out today; nothing is
///    moved. RetroCore's is OneDrive\Documents\RetroCore with its config.json, Machines, Cache, Downloads and
///    Screenshots. The data root also holds the marker retro-home.json naming the app, Exports and Themes.
///  - the local application data folder, then the app's name: logs and crash.log only.
/// The layout under Machines belongs to the app's machine classes; this class never invents machine folders. When the
/// pointer names a folder that is not there (a drive unplugged), <see cref="State"/> is <see cref="HomeState.Missing"/>
/// and nothing is made: the app says so and offers <see cref="LookAgain"/>, <see cref="UseHome"/> or
/// <see cref="UseDefaultHome"/>. <see cref="MoveHome"/> copies the data root as a whole and then changes the pointer.
/// The roaming application data folder is no longer used; <see cref="CopyOld"/> brings files over once.
/// <para><b>Tests</b></para>
/// A test gives its own folders to the constructor, so it never touches the real ones.
/// </remarks>
public sealed class AppFolders
{
    /// <summary>
    /// The marker file in a home folder; it names the app the folder belongs to.
    /// </summary>
    public const string MarkerName = "retro-home.json";

    /// <summary>
    /// The pointer file in the fixed folder: it names the data root.
    /// </summary>
    public const string PointerName = "data-root.json";

    // Where this morning's build (2026-12-04) kept the pointer, in the hidden local folder; read once and moved into
    // the fixed folder, so a data root already chosen is kept.
    private const string EarlyNoteName = "home.json";

    private readonly FreeSpaceReader _freeSpace;
    private readonly string _defaultHome;
    private readonly bool _givenForRun;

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
    /// Says the home folder changed.
    /// </summary>
    /// <param name="home">
    /// The home folder in use from now on.
    /// </param>
    public delegate void HomeChange(string home);

    /// <summary>
    /// Raised when the home folder changes: moved, picked by hand, back to the default, or found again. An app that keeps
    /// folder paths reads them again here.
    /// </summary>
    public event HomeChange? HomeChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppFolders"/> class with given roots, and reads the note that says
    /// where a moved home folder is; a test passes its own roots.
    /// </summary>
    /// <param name="appName">
    /// The app's name, the folder under each root: "RetroCore".
    /// </param>
    /// <param name="homeRoot">
    /// Where the home folder starts, normally the user's folder.
    /// </param>
    /// <param name="localRoot">
    /// Where the hidden folder goes, normally the local application data folder.
    /// </param>
    /// <param name="oldRoot">
    /// Where the app kept its files before, normally the roaming application data folder; null when there is none.
    /// </param>
    /// <param name="freeSpace">
    /// Reads the free space before a copy; null reads the real disk. A test passes its own to act out a full disk.
    /// </param>
    public AppFolders(string appName, string homeRoot, string localRoot, string? oldRoot, FreeSpaceReader? freeSpace = null)
    {
        _freeSpace = freeSpace ?? RealFreeSpace;
        if (string.IsNullOrWhiteSpace(appName) || appName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("The app name must be a plain folder name.", nameof(appName));
        AppName = appName;
        _defaultHome = Path.Combine(homeRoot, appName);
        Data = Path.Combine(localRoot, appName);
        Old = oldRoot != null ? Path.Combine(oldRoot, appName) : null;
        Home = _defaultHome;
        string? noted = ReadPointer();
        if (noted != null)
        {
            Home = noted;
            State = Directory.Exists(noted) ? HomeState.Moved : HomeState.Missing;
        }
    }

    // A home given for one run (ForOneRun): no pointer is read, and none may be written.
    private AppFolders(string appName, string home, FreeSpaceReader? freeSpace)
    {
        _freeSpace = freeSpace ?? RealFreeSpace;
        AppName = appName;
        _defaultHome = home;
        Data = home;
        Old = null;
        Home = home;
        _givenForRun = true;
        State = Directory.Exists(home) ? HomeState.Default : HomeState.Missing;
    }

    /// <summary>
    /// Gets the app's name.
    /// </summary>
    public string AppName { get; }

    /// <summary>
    /// Gets or sets what is called with the new copy's path straight after a copy is made, before it is checked; for a
    /// test that holds a file in the copy open, as a virus scanner or the search indexer may (BUGS.md B1).
    /// </summary>
    internal Action<string>? Copied { get; set; }

    /// <summary>
    /// Gets the data root: everything the app keeps, where the pointer says; the fixed folder when there is no pointer.
    /// </summary>
    public string Home { get; private set; }

    /// <summary>
    /// Gets the fixed folder: the user's folder, then the app's name (C:\Users\name\RetroCore). It holds the pointer, and
    /// is the data root when there is no pointer.
    /// </summary>
    public string DefaultHome => _defaultHome;

    /// <summary>
    /// Gets the pointer file in the fixed folder.
    /// </summary>
    public string Pointer => Path.Combine(_defaultHome, PointerName);

    /// <summary>
    /// Gets whether the home folder is where it starts, moved, or missing.
    /// </summary>
    public HomeState State { get; private set; }

    /// <summary>
    /// Gets whether the data root was given for this run only (<see cref="ForOneRun"/>): no pointer is read or written,
    /// and the home cannot be changed.
    /// </summary>
    public bool IsGivenForRun => _givenForRun;

    /// <summary>
    /// Gets a settings folder inside the data root, for an app that has no layout of its own for its settings. An app
    /// with its own layout (RetroCore's config.json at the top of its data root) keeps it.
    /// </summary>
    public string Settings => Path.Combine(Home, "Settings");

    /// <summary>
    /// Gets the themes folder inside the data root: one file per user theme.
    /// </summary>
    public string Themes => Path.Combine(Home, "Themes");

    /// <summary>
    /// Gets the machines folder inside the data root. What is inside it belongs to the app's machine classes: they name
    /// each machine's folder and its media folders (Disks, HardDisks, Tapes, SaveStates, ROMs); this class makes none.
    /// </summary>
    public string Machines => Path.Combine(Home, "Machines");

    /// <summary>
    /// Gets the exports folder inside the data root: where File, Export machine saves and File, Import machine opens
    /// by default (UI style guide, backup of machines); the file picker can still choose any other place.
    /// </summary>
    public string Exports => Path.Combine(Home, "Exports");

    /// <summary>
    /// Gets the hidden folder: the local application data folder, then the app's name. Logs and crash.log only; it never
    /// moves.
    /// </summary>
    public string Data { get; }

    /// <summary>
    /// Gets the logs folder inside the hidden folder.
    /// </summary>
    public string Logs => Path.Combine(Data, "Logs");

    /// <summary>
    /// Gets the cache folder inside the data root; what is in it may be deleted at any time.
    /// </summary>
    public string Cache => Path.Combine(Home, "Cache");

    /// <summary>
    /// Gets the folder the app used before (roaming application data, then the app's name); null when there is none.
    /// </summary>
    public string? Old { get; }

    /// <summary>
    /// Gives folders whose data root is one given folder, for this run only: no pointer file is read or written, so the
    /// user's own pointer and data root are never changed.
    /// </summary>
    /// <param name="appName">
    /// The app's name: "RetroCore".
    /// </param>
    /// <param name="home">
    /// The data root, a full path, laid out as the app lays out its data root (an existing one can be given as it is).
    /// Logs and crash.log go in its Logs folder.
    /// </param>
    /// <param name="freeSpace">
    /// Reads the free space before a copy; null reads the real disk.
    /// </param>
    /// <returns>
    /// The folders; nothing is made on disk until <see cref="Create"/>. <see cref="State"/> is
    /// <see cref="HomeState.Missing"/> when the folder is not there.
    /// </returns>
    /// <remarks>
    /// <para>For a container (Docker) where the data comes from a folder mounted from outside, and for a run that must
    /// not touch the user's settings (Ronny, 2026-12-10: '--home /data', the folder IS the home). Changing the home
    /// (<see cref="UseHome"/>, <see cref="UseDefaultHome"/>, <see cref="MoveHome"/>) is refused: it would write a
    /// pointer.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="appName"/> is not a plain folder name or <paramref name="home"/> is not a full path.
    /// </exception>
    public static AppFolders ForOneRun(string appName, string home, FreeSpaceReader? freeSpace = null)
    {
        if (string.IsNullOrWhiteSpace(appName) || appName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("The app name must be a plain folder name.", nameof(appName));
        if (string.IsNullOrWhiteSpace(home) || !Path.IsPathFullyQualified(home))
            throw new ArgumentException("The home folder must be a full path.", nameof(home));
        return new AppFolders(appName, Path.GetFullPath(home), freeSpace);
    }

    /// <summary>
    /// Gives the real folders of this user for an app.
    /// </summary>
    /// <param name="appName">
    /// The app's name: "RetroCore".
    /// </param>
    /// <returns>
    /// The folders; nothing is made on disk until <see cref="Create"/>.
    /// </returns>
    public static AppFolders For(string appName)
    {
        // DoNotVerify: on Linux ~/.local/share and ~/.config are not there for a new user, and .NET then gives an empty text,
        // so the logs would go in the folder the program was started from. Create makes the folder.
        return new AppFolders(
            appName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify));
    }

    /// <summary>
    /// Makes the fixed folder, the logs folder, and in the data root its marker, Exports and Themes; does nothing to the
    /// data root while it is missing. Machine folders are the app's to make.
    /// </summary>
    /// <returns>
    /// False when the home folder is missing: the app says so and offers <see cref="UseHome"/> or
    /// <see cref="UseDefaultHome"/>.
    /// </returns>
    public bool Create()
    {
        // A home given for one run is also where the logs go: when it is not there, nothing is made in its place.
        if (_givenForRun && State == HomeState.Missing)
            return false;
        Directory.CreateDirectory(_defaultHome);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Logs);
        if (State == HomeState.Missing)
            return false;
        Directory.CreateDirectory(Home);
        Directory.CreateDirectory(Themes);
        Directory.CreateDirectory(Exports);
        string marker = Path.Combine(Home, MarkerName);
        if (!File.Exists(marker))
            WriteJson(marker, "app", AppName);
        return true;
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
    /// Points the app at a home folder that is already there, such as one picked by hand after a drive letter changed.
    /// </summary>
    /// <param name="folder">
    /// The folder, a full path. It must hold this app's marker, or be empty, unless <paramref name="takeOver"/>.
    /// </param>
    /// <param name="takeOver">
    /// True to take over a folder the app already keeps its data in without a marker (RetroCore's
    /// Documents\RetroCore): the marker is written into it and nothing else is touched.
    /// </param>
    /// <returns>
    /// Null when it is now in use; otherwise why not, in words for the screen.
    /// </returns>
    public string? UseHome(string folder, bool takeOver = false)
    {
        RefuseIfGivenForRun();
        if (!Path.IsPathFullyQualified(folder))
            return "The folder must be a full path.";
        folder = Path.GetFullPath(folder);
        if (!Directory.Exists(folder))
            return "The folder " + folder + " is not there.";
        string marker = Path.Combine(folder, MarkerName);
        if (File.Exists(marker))
        {
            if (ReadJson(marker, "app") != AppName)
                return "The folder " + folder + " belongs to another app.";
        }
        else if (!takeOver && Directory.GetFileSystemEntries(folder).Length != 0)
        {
            return "The folder " + folder + " is not a " + AppName + " folder and is not empty.";
        }
        else if (takeOver)
        {
            WriteJson(marker, "app", AppName);
        }

        SetHome(folder);
        return null;
    }

    /// <summary>
    /// Looks again for a missing home folder, such as after a drive was plugged back in.
    /// </summary>
    /// <returns>
    /// True when the home folder is there now.
    /// </returns>
    public bool LookAgain()
    {
        if (State == HomeState.Missing && Directory.Exists(Home))
        {
            State = HomeState.Moved;
            HomeChanged?.Invoke(Home);
        }

        return State != HomeState.Missing;
    }

    /// <summary>
    /// Goes back to the home folder where it starts; files in a moved one are not touched.
    /// </summary>
    public void UseDefaultHome()
    {
        SetHome(_defaultHome);
    }

    /// <summary>
    /// Moves the whole home folder somewhere else, such as a big drive: copies everything, checks the copy, and only
    /// then uses the new place. The old folder is kept, so nothing is lost if anything goes wrong.
    /// </summary>
    /// <param name="folder">
    /// The new home folder, a full path; it must not exist yet, or be empty.
    /// </param>
    /// <returns>
    /// What happened, with the sizes, for the screen.
    /// </returns>
    public MoveResult MoveHome(string folder)
    {
        RefuseIfGivenForRun();
        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException("The new home folder must be a full path.", nameof(folder));
        folder = Path.GetFullPath(folder);
        if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length != 0)
            return new MoveResult(MoveOutcome.NotEmpty, Home, 0, 0);
        if (State == HomeState.Missing || !Directory.Exists(Home))
            return new MoveResult(MoveOutcome.HomeMissing, Home, 0, 0);
        string? parent = Path.GetDirectoryName(folder);
        long needed = FolderSize(Home);
        long free = _freeSpace(parent ?? folder);
        if (needed > free)
            return new MoveResult(MoveOutcome.NotEnoughSpace, Home, needed, free);

        // Copied straight into its place, never under a side name and renamed (Ronny, 2026-12-06): a rename straight
        // after the copy was refused now and then while something outside the program (a virus scanner or the search
        // indexer, not proved) still had a just-copied file open (BUGS.md B1, RetroCommander B6). The safety stays: the
        // new place is used only after the copy is checked, and a failed copy is taken away again. The folder was
        // absent or empty (checked above), so taking it away loses nothing.
        try
        {
            CopyFolder(Home, folder);
            Copied?.Invoke(folder);
            if (FolderSize(folder) != needed)
                throw new IOException("The copy of " + Home + " is not the same size as the original.");
        }
        catch (IOException)
        {
            DeleteSide(folder);
            throw;
        }

        SetHome(folder);
        return new MoveResult(MoveOutcome.Moved, folder, needed, free);
    }

    /// <summary>
    /// Copies a file or a folder from the old place to a new one, once: only when the new place does not have it yet,
    /// and only when it fits. The old one is never deleted.
    /// </summary>
    /// <remarks>
    /// Before copying, the size of what is copied is measured against the free space at the new place. When it does
    /// not fit, nothing is copied and the result says to keep using the old place; the app says so on screen (RetroCore
    /// had 33 GB of files and 22.6 GB free). The copy goes straight to its real name with a mark file beside it until it is
    /// complete, so a copy that fails or is cut off half-way never looks like a finished one; the half is taken away again.
    /// </remarks>
    /// <param name="name">
    /// The file or folder name inside <see cref="Old"/>: "ui-settings.json".
    /// </param>
    /// <param name="toFolder">
    /// Where it goes: <see cref="Settings"/>, <see cref="Machines"/> or <see cref="Data"/>.
    /// </param>
    /// <returns>
    /// What happened and which path the app uses from now on, for it to report (the log, or a line on screen).
    /// </returns>
    public CopyResult CopyOld(string name, string toFolder)
    {
        string to = Path.Combine(toFolder, name);

        // A copy cut off half-way (its mark is still there): taken away, and made again below.
        if (File.Exists(to + ".copying"))
        {
            DeleteSide(to);
            DeleteSide(to + ".copying");
        }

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

        // Copied straight to its real name, never renamed (BUGS.md B1: a rename straight after the copy was refused
        // now and then). An empty mark file "<name>.copying" stands beside it while it is copied, so a copy cut off by
        // a crash never looks finished: the mark is still there at the next start, and the half copy is made again
        // (see the top of this method).
        string mark = to + ".copying";
        try
        {
            Directory.CreateDirectory(toFolder);
            File.WriteAllText(mark, string.Empty);
            if (file)
            {
                File.Copy(from, to, overwrite: false);
                Copied?.Invoke(to);
            }
            else
            {
                CopyFolder(from, to);
                Copied?.Invoke(to);
            }

            File.Delete(mark);
        }
        catch (IOException)
        {
            // A full disk or a locked file part-way: the half copy goes, the old place stays in use, and the error is
            // passed on so the app can say what happened.
            DeleteSide(to);
            DeleteSide(mark);
            throw;
        }

        return new CopyResult(name, CopyOutcome.Copied, to, to, needed, free);
    }

    // Uses a data root from now on, and writes or removes the pointer so the next start finds it.
    // The pointer is written FIRST; Home and State change only after it is on disk, so whoever watches Home never
    // sees a move that is still being written, and a pointer that cannot be written leaves the old home in use
    // (RetroCommander, 2026-12-09: a test saw the new Home and deleted the folders while data-root.json.new was open).
    private void SetHome(string folder)
    {
        RefuseIfGivenForRun();
        string pointer = Pointer;
        HomeState state;
        if (string.Equals(Path.GetFullPath(folder), Path.GetFullPath(_defaultHome), StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(pointer))
                File.Delete(pointer);
            state = HomeState.Default;
        }
        else
        {
            Directory.CreateDirectory(_defaultHome);
            WriteJson(pointer, "dataRoot", folder);
            state = HomeState.Moved;
        }

        Home = folder;
        State = state;
        HomeChanged?.Invoke(folder);
    }

    // A home given for one run is never changed: changing it would write the pointer of the user's own data root.
    private void RefuseIfGivenForRun()
    {
        if (_givenForRun)
            throw new InvalidOperationException("The home folder " + Home + " was given for this run only; it cannot be changed or moved.");
    }

    // The pointer in the fixed folder; a pointer left by this morning's build in the hidden folder is moved there once.
    private string? ReadPointer()
    {
        string pointer = Pointer;
        if (File.Exists(pointer))
        {
            string? root = ReadJson(pointer, "dataRoot");
            return root != null && Path.IsPathFullyQualified(root) ? root : null;
        }

        string early = Path.Combine(Data, EarlyNoteName);
        if (!File.Exists(early))
            return null;
        string? home = ReadJson(early, "home");
        if (home == null || !Path.IsPathFullyQualified(home))
            return null;
        Directory.CreateDirectory(_defaultHome);
        WriteJson(pointer, "dataRoot", home);
        File.Delete(early);
        return home;
    }

    private static string? ReadJson(string file, string name)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
            return doc.RootElement.TryGetProperty(name, out JsonElement e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
        }
        catch (JsonException)
        {
            // A damaged note or marker counts as none; the default home is used and the app can say so.
            return null;
        }
    }

    // Written through a side file, so a crash never leaves half a note.
    private static void WriteJson(string file, string name, string value)
    {
        string side = file + ".new";
        using (FileStream stream = File.Create(side))
        using (Utf8JsonWriter w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString(name, value);
            w.WriteEndObject();
        }

        File.Move(side, file, overwrite: true);
    }

    // The real free space on the disk a folder is on (the folder itself may not exist yet).
    private static long RealFreeSpace(string folder)
    {
        string? root = Path.GetPathRoot(Path.GetFullPath(folder));
        return new DriveInfo(string.IsNullOrEmpty(root) ? folder : root).AvailableFreeSpace;
    }

    /// <summary>
    /// Measures a folder: every file in it and in every folder under it.
    /// </summary>
    /// <param name="folder">
    /// The folder.
    /// </param>
    /// <returns>
    /// The bytes; 0 when the folder is not there.
    /// </returns>
    public static long SizeOf(string folder)
    {
        return Directory.Exists(folder) ? FolderSize(folder) : 0;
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
/// Where the home folder is.
/// </summary>
public enum HomeState
{
    /// <summary>
    /// Where it starts: the user's folder, then the app's name (C:\Users\name\RetroCore: no space, no folder in between, Ronny 2026-12-04).
    /// </summary>
    Default,

    /// <summary>
    /// Moved somewhere else, and there.
    /// </summary>
    Moved,

    /// <summary>
    /// Moved somewhere that is not there now (a drive unplugged or renamed); nothing is made until the user chooses.
    /// </summary>
    Missing,
}

/// <summary>
/// What <see cref="AppFolders.MoveHome"/> did.
/// </summary>
public enum MoveOutcome
{
    /// <summary>
    /// Copied and in use; the old folder is still there.
    /// </summary>
    Moved,

    /// <summary>
    /// It does not fit at the new place; nothing was copied.
    /// </summary>
    NotEnoughSpace,

    /// <summary>
    /// The new place already holds files; nothing was copied.
    /// </summary>
    NotEmpty,

    /// <summary>
    /// The home folder itself is not there, so there is nothing to move.
    /// </summary>
    HomeMissing,
}

/// <summary>
/// The result of moving the home folder.
/// </summary>
/// <param name="Outcome">
/// What happened.
/// </param>
/// <param name="Home">
/// The home folder in use from now on.
/// </param>
/// <param name="Needed">
/// The bytes the home folder takes; 0 when nothing was measured.
/// </param>
/// <param name="Free">
/// The bytes free at the new place; 0 when nothing was measured.
/// </param>
public readonly record struct MoveResult(MoveOutcome Outcome, string Home, long Needed, long Free);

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

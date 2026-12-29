//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using RetroFrame.Storage;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The Storage page for an app's Settings: every folder the app uses with its size and an Open button, and the button
/// that moves the whole data folder (UI style guide section 17).
/// </summary>
/// <remarks>
/// An app adds it as a section: <c>tab.Sections.Add(new SettingsSection { Title = "Storage", Content = new
/// StorageSettings(folders) })</c>. A move applies at once, like the theme; it is not part of Save and Cancel. Sizes
/// are measured away from the screen's thread, so a big machines folder never stops the window. An app that does not
/// use every folder passes a list of its own.
/// </remarks>
public sealed class StorageSettings : UserControl
{
    private readonly AppFolders _folders;
    private readonly HomeFolderCheck.FolderPicker? _pick;
    private readonly IReadOnlyList<StorageFolder> _shown;
    private readonly Grid _rows;
    private readonly Button _move;
    private readonly TextBlock _result;

    /// <summary>
    /// Initializes a new instance of the <see cref="StorageSettings"/> class.
    /// </summary>
    /// <param name="folders">
    /// The app's folders.
    /// </param>
    /// <param name="pick">
    /// Asks for the new data folder; null uses the system's folder picker. A test passes its own.
    /// </param>
    /// <param name="shown">
    /// The folders this app uses, in the order they are listed. Null lists the data folder, Settings, Machines,
    /// Exports, Logs and Cache.
    /// </param>
    public StorageSettings(AppFolders folders, HomeFolderCheck.FolderPicker? pick = null, IReadOnlyList<StorageFolder>? shown = null)
    {
        _shown = shown ?? AllFolders();
        _folders = folders;
        _pick = pick;
        _rows = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), ColumnSpacing = 12, RowSpacing = 8, Name = "StorageRows" };
        _move = new Button { Content = "Move data folder...", Name = "StorageMove", HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(_move, "Copy the whole data folder to another place, such as a bigger drive, and point to it there. The old folder is kept.");
        _move.Click += async (_, _) => await AskAndMoveAsync();
        _result = new TextBlock { Name = "StorageResult", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap, IsVisible = false };

        TextBlock intro = new TextBlock
        {
            Text = "Everything you keep is in the data folder. The file " + folders.Pointer + " says where that is; logs are in a hidden folder on this PC.",
            TextWrapping = global::Avalonia.Media.TextWrapping.Wrap,
        };
        intro.Classes.Add("secondary");
        StackPanel all = new StackPanel { Spacing = 12 };
        all.Children.Add(intro);
        all.Children.Add(_rows);
        all.Children.Add(_move);
        all.Children.Add(_result);
        Content = all;
        Fill();
    }

    /// <summary>
    /// Gets the folders shown, for the app's commands and its MCP server.
    /// </summary>
    public AppFolders Folders => _folders;

    /// <summary>
    /// Moves the whole data folder, away from the screen's thread, and shows what happened; the app's named command
    /// and its MCP server call this.
    /// </summary>
    /// <param name="folder">
    /// The new data folder, a full path.
    /// </param>
    /// <returns>
    /// What happened; null when the move failed part-way (the reason is shown, the old folder stays in use).
    /// </returns>
    public async Task<MoveResult?> MoveAsync(string folder)
    {
        _move.IsEnabled = false;
        Show("Copying the data folder to " + folder + " ...", false);
        try
        {
            MoveResult r = await Task.Run(() => _folders.MoveHome(folder));
            Show(Describe(r, folder), r.Outcome != MoveOutcome.Moved);
            Fill();
            return r;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Show("The data folder could not be moved: " + e.Message + " Nothing changed; the old folder is still in use.", true);
            return null;
        }
        finally
        {
            _move.IsEnabled = true;
        }
    }

    /// <summary>
    /// Shows the folders again and measures their sizes.
    /// </summary>
    public void Fill()
    {
        _rows.Children.Clear();
        _rows.RowDefinitions.Clear();
        for (int i = 0; i < _shown.Count; i++)
            Row(_shown[i].Name, _shown[i].Where(_folders));
    }

    private static StorageFolder[] AllFolders() => new[]
    {
        new StorageFolder("Data folder", f => f.Home),
        new StorageFolder("Settings", f => f.Settings),
        new StorageFolder("Machines", f => f.Machines),
        new StorageFolder("Exports", f => f.Exports),
        new StorageFolder("Logs", f => f.Logs),
        new StorageFolder("Cache", f => f.Cache),
    };

    /// <summary>
    /// Writes a size the way the page shows it.
    /// </summary>
    /// <param name="bytes">
    /// The size in bytes.
    /// </param>
    /// <returns>
    /// "512 bytes", "3.4 MB" or "33.5 GB".
    /// </returns>
    public static string SizeText(long bytes)
    {
        if (bytes < 1024)
            return bytes.ToString(CultureInfo.CurrentCulture) + " bytes";
        string[] units = { "KB", "MB", "GB", "TB" };
        double size = bytes;
        int unit = -1;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return size.ToString(size < 10 ? "0.0" : "0", CultureInfo.CurrentCulture) + " " + units[unit];
    }

    private static string Describe(MoveResult r, string folder)
    {
        return r.Outcome switch
        {
            MoveOutcome.Moved => "Moved to " + r.Home + " (" + SizeText(r.Needed) + "). The old folder is kept; delete it yourself when you are sure.",
            MoveOutcome.NotEnoughSpace => "Not moved: the data folder takes " + SizeText(r.Needed) + ", and only " + SizeText(r.Free) + " is free at " + folder + ".",
            MoveOutcome.NotEmpty => "Not moved: " + folder + " already holds files. Choose an empty or a new folder.",
            _ => "Not moved: the data folder itself is not there.",
        };
    }

    private void Row(string name, string path)
    {
        int at = _rows.RowDefinitions.Count;
        _rows.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        TextBlock label = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center };
        SelectableTextBlock where = new SelectableTextBlock { Text = path, VerticalAlignment = VerticalAlignment.Center, TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis, Name = "StoragePath_" + name.Replace(" ", string.Empty, StringComparison.Ordinal) };
        where.Classes.Add("secondary");
        ToolTip.SetTip(where, path);
        TextBlock size = new TextBlock { Text = "measuring...", VerticalAlignment = VerticalAlignment.Center, Name = "StorageSize_" + name.Replace(" ", string.Empty, StringComparison.Ordinal) };
        size.Classes.Add("secondary");
        Button open = new Button { Content = "Open", Name = "StorageOpen_" + name.Replace(" ", string.Empty, StringComparison.Ordinal) };
        ToolTip.SetTip(open, "Open " + path + " in the file manager");
        open.Click += async (_, _) => await OpenAsync(path);
        Grid.SetRow(label, at);
        Grid.SetRow(where, at);
        Grid.SetRow(size, at);
        Grid.SetRow(open, at);
        Grid.SetColumn(where, 1);
        Grid.SetColumn(size, 2);
        Grid.SetColumn(open, 3);
        _rows.Children.Add(label);
        _rows.Children.Add(where);
        _rows.Children.Add(size);
        _rows.Children.Add(open);

        // Measured away from the screen's thread: 33 GB of machines takes a while to count.
        // The control's own dispatcher, taken here on the screen's thread. The global UIThread must not be
        // read from the pool thread: in headless tests it is reset before each test, and the first thread to read
        // it becomes the UI thread (RetroCommander B11).
        global::Avalonia.Threading.Dispatcher ui = size.Dispatcher;
        _ = Task.Run(() => AppFolders.SizeOf(path)).ContinueWith(t => ui.Post(() => size.Text = t.IsCompletedSuccessfully ? SizeText(t.Result) : "unknown"), TaskScheduler.Default);
    }

    private async Task OpenAsync(string path)
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top == null)
            return;
        Directory.CreateDirectory(path);
        global::Avalonia.Platform.Storage.IStorageFolder? where = await top.StorageProvider.TryGetFolderFromPathAsync(new Uri(path));
        if (where == null || !await top.Launcher.LaunchFileAsync(where))
            Show("The file manager could not open " + path + ".", true);
    }

    private async Task AskAndMoveAsync()
    {
        string? folder = _pick != null ? await _pick("Move the data folder to") : await SystemPickAsync();
        if (folder == null)
            return;

        // A picked parent gets the app's own folder inside it, so D:\ becomes D:\RetroCommander, never D:\ itself.
        if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length != 0 && !File.Exists(Path.Combine(folder, AppFolders.MarkerName)))
            folder = Path.Combine(folder, _folders.AppName);
        await MoveAsync(folder);
    }

    private async Task<string?> SystemPickAsync()
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top == null)
            return null;
        System.Collections.Generic.IReadOnlyList<global::Avalonia.Platform.Storage.IStorageFolder> picked = await top.StorageProvider.OpenFolderPickerAsync(new global::Avalonia.Platform.Storage.FolderPickerOpenOptions { Title = "Move the data folder to", AllowMultiple = false });
        return picked.Count == 0 ? null : global::Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(picked[0]);
    }

    private void Show(string text, bool problem)
    {
        _result.Text = text;
        _result.IsVisible = true;
        _result.Classes.Set("warning-text", problem);
    }
}

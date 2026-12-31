# RetroFrame.Storage

## What it is

The folders a Retro desktop app keeps its files in, as one small class with no user interface:
`AppFolders`.

- A **fixed folder** per app, the user's folder then the app's name (`%USERPROFILE%\<app>`). It always
  exists and holds a pointer file, `data-root.json`, that names the data root.
- The **data root** (`Home`): everything the app keeps. Without a pointer file it is the fixed folder
  itself; the user can put it anywhere else, such as a synced folder or another drive.
- A **hidden local folder** (`Data`) for logs.

## Install

```powershell
dotnet add package RetroFrame.Storage --prerelease
```

The package is on nuget.org as a pre-release version. It is built for .NET 10 and .NET 11 and has no
dependency on Avalonia or any other UI library.

## Using it

```csharp
using RetroFrame.Storage;

AppFolders folders = AppFolders.For("MyApp");   // nothing is made on disk yet
folders.Create();                                // makes the folders that are missing

string settings = Path.Combine(folders.Home, "config.json");
string logs = folders.Data;
```

- `State` says whether the data root is there. When the pointer names a folder that is missing (a drive
  that is unplugged), nothing is made: the app tells the user and offers `LookAgain`, `UseHome` (pick
  another folder) or `UseDefaultHome`.
- `MoveHome` copies the whole data root to a new folder, checks the free space first, and then changes
  the pointer.
- `CopyOld` brings files over once from the folder an older version of the app used.
- `HomeChanged` is raised when the data root changes, so the app can read its paths again.
- `AppFolders.ForOneRun` gives folders for one run with a data root named on the command line, without
  writing a pointer.
- A test passes its own roots to the constructor, so it never touches the user's real folders.

## Related

[RetroFrame.Avalonia](https://www.nuget.org/packages/RetroFrame.Avalonia) has the settings page that
shows these folders and lets the user move the data root.

## Licence

MIT. Source: <https://github.com/RetroCoreLabs/RetroFrame>

# RetroFrame

**One look for every Retro desktop app.** RetroFrame is the shared UI package for the RetroCore Labs desktop
apps built with [Avalonia](https://avaloniaui.net/): RetroAdmin, RetroTerm, RetroCore, RetroCommander and
RetroSchematic. It replaces the copies of the theme file each app used to carry, which had drifted apart.

The rules it follows are the UI style guide in the
[repo-standards](https://github.com/RetroCoreLabs/repo-standards) repository
(`standards/UI-STYLE-GUIDE.md`). When this package and the guide disagree, the guide wins.

## What is in it

- **Themes** (`RetroFrame.Avalonia.Themes`): every theme the apps offered, Retro Dark (the guide's reference
  palette), thirteen more from the theme lab, and "Follow Windows". Each theme belongs to a group: Retro, Modern,
  Accessible or Your themes. One colour per role in the guide (window, panel, line, text,
  secondary and muted text, accent, warning, fault, screen), published as `Ui...Brush` resources. Picking
  a theme re-colours every open window at once.
- **Styles** (`avares://RetroFrame.Avalonia/Styles/RetroFrame.axaml`): the fonts, the five text sizes, buttons
  (accent, danger, icon), the card, the red error strip, the title row, the bottom row, status lights and
  the data grid.
- **Frame parts** (`RetroFrame.Avalonia.Controls`): `AppFrame` (title row, side panel, work area, bottom row),
  `PageTabs`, `SideMenu` (filter, grouping, rows, description with a title line that folds and an edge that drags), `SettingsTab` (sections, Appearance, About, Save and
  Cancel), `AboutPage` (icon, version and credits with links, for About), `StorageSettings` (the folders the app uses), `ThemePickerButton` and `ThemeChoices`, item tiles and icons, `WindowPlacement`.
- **Theme picker** (`ThemePickerButton` in the bottom row, `ThemeChoices` in Settings, Appearance): a Light theme |
  Dark theme switch that opens on the list in use, and the themes as picture tiles, three per row, in foldable groups
  with counts. Which groups are folded is remembered. Your themes ends with a dashed "+ New theme" tile; it and
  "Edit themes..." open the theme editor (through the app's Settings command when the picker is in an `AppFrame`).
- **App folders** (`AppFolders`, in its own package `RetroFrame.Storage` with no Avalonia): a fixed folder per app
  (`%USERPROFILE%\<app>`) holding a pointer file that names the data root, where everything the app keeps lives in
  its own layout; logs in the hidden local folder; a one-time copy of old files.
- **Tab strip** (`PageTabs`): the standard tabs for every app: an icon, a title and a detail line per tab, status dots,
  a right-click menu the app fills, overflow, new tab and drag.
- **Tab style**: ONE shared setting in Settings, Appearance (`TabLookChoices`), two lines (the default) or card,
  saved with the theme choice. Every tab strip follows it; apps do not keep their own choice or set the look in code.
  An app gives it a command of its own (for example `ui.tabs.style`) through `PickTabLook` or the theme manager's
  `SetTabLook`.
- **User themes**: the theme manager makes, changes, renames and deletes the user's own themes, one file each;
  `ThemeEditor` in Settings, Appearance, with the contrast check.
- **Blocking windows** (`Dialogs`): errors, confirmations, questions and the questions asked on closing, one look for
  every app; `Dialogs.Open` lets an app's MCP server read them and press a button by its words.
- **Tool windows** (`ToolWindows`): one copy of each tool, in a window of its own or as a tab of the main window,
  moved between the two with `PopOutButton`; where each was last is remembered.
- **Named commands** (`RetroFrame.Avalonia.Commands.UiCommands`): one list of window actions for the menu, the
  buttons, the keys and the app's MCP server.
- **MCP server** (`AppMcpServer`, in its own package `RetroFrame.Mcp`): runs inside the app and offers every named
  command as a tool, on one port of this computer.
- **Contrast** (`RetroFrame.Avalonia.Themes.Contrast`): the contrast calculation the tests check every theme
  with.

## Install

```powershell
dotnet add package RetroFrame.Avalonia --prerelease
```

The packages are on nuget.org as pre-release versions, built for .NET 10 and .NET 11:

- [RetroFrame.Avalonia](https://www.nuget.org/packages/RetroFrame.Avalonia): themes, styles and frame parts.
- [RetroFrame.Storage](https://www.nuget.org/packages/RetroFrame.Storage): the app folders, with no UI. `RetroFrame.Avalonia` brings it along.
- `RetroFrame.Mcp`: the MCP server inside an app. Not in a release yet; it comes with the next one.

## Using it

In `App.axaml`, after Fluent:

```xml
<Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://RetroFrame.Avalonia/Styles/RetroFrame.axaml"/>
</Application.Styles>
```

and before the first window is shown:

```csharp
ThemeManager.Instance.Initialize(this, savedThemeId, id => SaveThemeChoice(id));
```

Colours in XAML are always `{DynamicResource UiTextBrush}` and friends (the names are in
`Themes/ThemeKeys.cs`), never a fixed colour.

## Building

Everything is under `src/`. Run `dotnet` from there:

```powershell
cd src
dotnet build -c Release -nodeReuse:false
dotnet test -c Release --no-build -nodeReuse:false
.\eng\publish-local.ps1        # packs into the local package folder beside the repositories, as 0.1.0-local.<time>
```

`publish-local.ps1` is for trying a change in an app before a release: the app then asks for version
`0.1.0-local.*` from that folder. After packing, restore the app with `dotnet restore --force-evaluate`, or it
keeps the previous pack.

A release is a tag: `v0.1.0-alpha.2` and so on. The publish workflow builds, tests, packs and sends the packages
to nuget.org and GitHub Packages. It refuses a tag without a pre-release ending.

## Packing an app for Windows, macOS and Linux

`src/eng/app-packaging/` holds the scripts that make the downloads of every Retro program: a `.zip` for Windows, a
`.tar.gz` with menu entries and an install script for Linux, and a `.tar.gz` with `.app` bundles for macOS. They name no
product. An app's release workflow checks out this repository and calls them:

```bash
bash retroframe/src/eng/app-packaging/package-linux.sh --from out/linux-x64 \
  --window 'RetroX25.Desktop|RetroX25|io.github.retrocorelabs.retrox25|X.25 in a window' \
  --command x25switch --command x25pad \
  --icon-png src/RetroX25.Desktop/Assets/icon-256.png --output out/RetroX25-linux-x64.tar.gz
```

What each argument is stands at the top of each script and in `common.sh`. `test.sh` tries them with stand-in programs.

## Status

New. Report a problem on the [issues page](https://github.com/RetroCoreLabs/RetroFrame/issues).

## Licence

MIT, see [LICENSE](LICENSE).

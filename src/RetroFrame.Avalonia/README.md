# RetroFrame.Avalonia

## What it is

One look for every Retro desktop app: the themes, the shared control styles and the frame parts for
programs built with [Avalonia](https://avaloniaui.net/). RetroCore, RetroTerm, RetroCommander,
RetroSchematic and RetroAdmin use it, so they look and behave alike.

## Install

```powershell
dotnet add package RetroFrame.Avalonia --prerelease
```

The package is on nuget.org as a pre-release version. It is built for .NET 10 and .NET 11.

## What is in it

- **Themes** (`RetroFrame.Avalonia.Themes`): Retro Dark and more, in the groups Retro, Modern,
  Accessible and Your themes, plus "Follow Windows". One colour per role (window, panel, line, text,
  accent, warning, fault, screen), published as `Ui...Brush` resources. Picking a theme re-colours every
  open window at once. The user can make, change, rename and delete themes of their own.
- **Styles** (`avares://RetroFrame.Avalonia/Styles/RetroFrame.axaml`): fonts, five text sizes, buttons,
  the card, the error strip, the title row, the bottom row, status lights and the data grid.
- **Frame parts** (`RetroFrame.Avalonia.Controls`): `AppFrame` (title row, side panel, work area,
  bottom row), `PageTabs`, `SideMenu`, `SettingsTab`, `AboutPage`, `StorageSettings`,
  `ThemePickerButton`, `ThemeChoices`, `ThemeEditor` and `WindowPlacement`.
- **Tool windows** (`ToolWindows`): one copy of each tool, in a window of its own or as a tab of the main
  window, moved between the two with `PopOutButton`.
- **Named commands** (`RetroFrame.Avalonia.Commands.UiCommands`): one list of window actions for the menu, the
  buttons, the keys and the app's MCP server. `FrameCommands.Add` adds the ones every app has (tabs, tools, theme,
  answering a question, reading the screen).
- **Blocking windows** (`Dialogs`): errors, confirmations and questions with one look.
- **Contrast** (`RetroFrame.Avalonia.Themes.Contrast`): the contrast calculation the themes are checked
  with.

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

Colours in XAML are always `{DynamicResource UiTextBrush}` and the other names in `ThemeKeys`, never a
fixed colour.

## Related

[RetroFrame.Storage](https://www.nuget.org/packages/RetroFrame.Storage) holds the folders an app keeps
its files in; this package depends on it.

## Licence

MIT. Source: <https://github.com/RetroCoreLabs/RetroFrame>

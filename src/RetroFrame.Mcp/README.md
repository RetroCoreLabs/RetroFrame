# RetroFrame.Mcp

## What it is

The MCP server inside a Retro desktop app. Every named window command of the app
(`RetroFrame.Avalonia.Commands.UiCommands`) becomes a tool, so an MCP client can do what a person at the
window can do: open a tool, close a tab, change the theme, read what is on the screen.

It runs inside the app, starts and stops with it, and listens on one port of this computer only
(127.0.0.1). Several clients can be connected at once; they all act on the same window.

## Install

```powershell
dotnet add package RetroFrame.Mcp --prerelease
```

It is built for .NET 10 and .NET 11 and uses the ASP.NET Core web server.

## Using it

```csharp
using RetroFrame.Mcp;

AppMcpServer server = await AppMcpServer.StartAsync(
    commands,                       // the app's UiCommands
    port: AppMcpServer.PortFrom(args, 5730),
    name: "MyApp",
    version: "1.0",
    instructions: "What the app is and which tool to call first.");
// ... when the window closes:
await server.DisposeAsync();
```

- The command `ui.tool.open` is the tool `ui_tool_open`: not every client takes dots in a tool name.
- A refused command comes back as an error with the app's own words.
- When the port is taken, `StartAsync` throws an `InvalidOperationException` with a message fit to show. It
  never picks another port, because a client set up for this one would then reach another program.
- `--mcp-port=N` on the app's command line picks another port (`PortFrom`).

## Related

[RetroFrame.Avalonia](https://www.nuget.org/packages/RetroFrame.Avalonia) has the window parts and the named
commands.

## Licence

MIT. Source: <https://github.com/RetroCoreLabs/RetroFrame>

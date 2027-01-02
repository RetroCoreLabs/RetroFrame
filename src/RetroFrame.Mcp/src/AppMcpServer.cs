//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using RetroFrame.Avalonia.Commands;

namespace RetroFrame.Mcp;

/// <summary>
/// The MCP server inside a desktop app: it starts and stops with the app, listens on one fixed TCP port of this
/// computer, and offers one tool for every named window command.
/// </summary>
/// <remarks>
/// <para><b>Why 127.0.0.1 only</b></para>
/// A tool does what the person at the window could do, with no password. On any other address, anyone who could reach
/// the port could use the app.
/// <para><b>When the port is taken</b></para>
/// The server does not start and says so; it never picks another port, because a client set up for this one would then
/// reach whatever else holds it.
/// </remarks>
public sealed class AppMcpServer : IAsyncDisposable
{
    private readonly WebApplication _app;

    private AppMcpServer(WebApplication app, int port)
    {
        _app = app;
        Port = port;
    }

    /// <summary>
    /// Gets the port.
    /// </summary>
    public int Port { get; }

    /// <summary>
    /// Gets the address clients connect to.
    /// </summary>
    public string Url => $"http://127.0.0.1:{Port}/mcp";

    /// <summary>
    /// Reads the port from the command line: --mcp-port=N or --mcp-port N.
    /// </summary>
    /// <param name="args">
    /// The program's arguments.
    /// </param>
    /// <param name="defaultPort">
    /// The app's own port, used when none is given.
    /// </param>
    /// <returns>
    /// The port.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the value is not a port number.
    /// </exception>
    public static int PortFrom(string[] args, int defaultPort)
    {
        ArgumentNullException.ThrowIfNull(args);
        for (int i = 0; i < args.Length; i++)
        {
            string? value = null;
            if (args[i].StartsWith("--mcp-port=", StringComparison.OrdinalIgnoreCase))
                value = args[i].Substring("--mcp-port=".Length);
            else if (string.Equals(args[i], "--mcp-port", StringComparison.OrdinalIgnoreCase))
                value = i + 1 < args.Length ? args[i + 1] : string.Empty;

            if (value == null)
                continue;
            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port > 0 && port < 65536)
                return port;
            throw new ArgumentException($"--mcp-port {value} is not a port number (1 to 65535).");
        }

        return defaultPort;
    }

    /// <summary>
    /// Starts the server.
    /// </summary>
    /// <param name="commands">
    /// The app's named window commands. One added later is offered too, the next time a client asks for the list.
    /// </param>
    /// <param name="port">
    /// The TCP port on 127.0.0.1.
    /// </param>
    /// <param name="name">
    /// The app's name, as the client shows it.
    /// </param>
    /// <param name="version">
    /// The app's version.
    /// </param>
    /// <param name="instructions">
    /// What the app is and which tool to call first, for the client to read.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the start.
    /// </param>
    /// <returns>
    /// The running server.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown, with a message fit to show, when the port is already in use.
    /// </exception>
    public static async Task<AppMcpServer> StartAsync(UiCommands commands, int port, string name, string version, string instructions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commands);
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = name, Version = version };
                options.ServerInstructions = instructions;
            })
            .WithHttpTransport()
            .WithListToolsHandler((request, ct) => ValueTask.FromResult(new ListToolsResult { Tools = ToolsOf(commands) }))
            .WithCallToolHandler((request, ct) => new ValueTask<CallToolResult>(Task.Run(() => Call(commands, request.Params?.Name ?? string.Empty, request.Params?.Arguments), ct)));

        WebApplication app = builder.Build();
        app.MapMcp("/mcp");
        try
        {
            await app.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsPortInUse(ex))
        {
            await app.DisposeAsync().ConfigureAwait(false);
            throw new InvalidOperationException(
                $"The MCP server is off: port {port} on 127.0.0.1 is already in use by another program. " +
                $"Close that program, or start {name} with --mcp-port=<another port>.", ex);
        }

        return new AppMcpServer(app, port);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        // A client that stays connected must not hold up the app's closing.
        using CancellationTokenSource soon = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        await _app.StopAsync(soon.Token).ConfigureAwait(false);
        await _app.DisposeAsync().ConfigureAwait(false);
    }

    private static List<Tool> ToolsOf(UiCommands commands)
    {
        IReadOnlyList<UiCommand> all = commands.All;
        List<Tool> tools = new List<Tool>(all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            UiCommand command = all[i];
            JsonObject schema = new JsonObject { ["type"] = "object", ["properties"] = new JsonObject() };
            if (command.ArgumentName != null)
            {
                schema["properties"]![command.ArgumentName] = new JsonObject { ["type"] = "string", ["description"] = command.ArgumentHelp };
                schema["required"] = new JsonArray(command.ArgumentName);
            }

            tools.Add(new Tool
            {
                Name = UiCommands.ToolName(command.Name),
                Description = command.Description,
                InputSchema = JsonSerializer.Deserialize<JsonElement>(schema.ToJsonString()),
            });
        }

        return tools;
    }

    private static CallToolResult Call(UiCommands commands, string name, IDictionary<string, JsonElement>? arguments)
    {
        try
        {
            UiCommand command = commands.Find(name) ?? throw new ArgumentException($"There is no tool called {name}.");
            string? argument = null;
            if (arguments != null)
            {
                string[] names = new string[arguments.Count];
                arguments.Keys.CopyTo(names, 0);
                for (int i = 0; i < names.Length; i++)
                {
                    // A misspelled name would otherwise be read as absent.
                    if (names[i] != command.ArgumentName)
                        throw new ArgumentException($"{name} has no argument called {names[i]}.");
                    JsonElement value = arguments[names[i]];
                    argument = value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
                }
            }

            return Text(commands.Run(command.Name, argument), false);
        }
        catch (ArgumentException ex)
        {
            return Text(ex.Message, true);
        }
    }

    private static CallToolResult Text(string text, bool isError) => new CallToolResult
    {
        Content = new List<ContentBlock> { new TextContentBlock { Text = text } },
        IsError = isError,
    };

    private static bool IsPortInUse(Exception ex)
    {
        for (Exception? e = ex; e != null; e = e.InnerException)
        {
            if (e is AddressInUseException || e is SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse })
                return true;
        }

        return false;
    }
}

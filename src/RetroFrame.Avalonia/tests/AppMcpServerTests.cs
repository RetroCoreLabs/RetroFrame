//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using NUnit.Framework;
using RetroFrame.Avalonia.Commands;
using RetroFrame.Mcp;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The MCP server inside an app, reached by a real client over its port.
/// </summary>
[TestFixture]
public class AppMcpServerTests
{
    private static int FreePort()
    {
        TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private static string TextOf(CallToolResult result) => ((TextContentBlock)result.Content[0]).Text;

    /// <summary>
    /// Every window command is a tool with its argument, it runs on the window's thread, and a refusal is an error with
    /// the app's own words.
    /// </summary>
    [AvaloniaTest]
    public async Task EveryCommandIsATool_AndRunsOnTheWindowsThread()
    {
        UiCommands commands = new UiCommands();
        bool onWindowsThread = false;
        Dispatcher window = Dispatcher.CurrentDispatcher;
        commands.Add(new UiCommand("ui.state", "Says what is open.", null, null, _ =>
        {
            onWindowsThread = window.CheckAccess();
            return "nothing open";
        }));
        commands.Add(new UiCommand("ui.tool.open", "Opens a tool.", "tool", "its name", a =>
            a == "log" ? "opened log" : throw new ArgumentException("There is no tool " + a + ".")));

        await using AppMcpServer server = await AppMcpServer.StartAsync(commands, FreePort(), "TestApp", "1.0", "A test.");
        await using McpClient client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(server.Url) }));
        Assert.That(client.ServerInfo.Name, Is.EqualTo("TestApp"));

        IList<McpClientTool> tools = await client.ListToolsAsync();
        Assert.That(tools.Count, Is.EqualTo(2));
        Assert.That(tools[1].Name, Is.EqualTo("ui_tool_open"));
        Assert.That(tools[1].JsonSchema.ToString(), Does.Contain("its name"));

        CallToolResult state = await client.CallToolAsync("ui_state");
        Assert.That(TextOf(state), Is.EqualTo("nothing open"));
        Assert.That(onWindowsThread, Is.True);

        CallToolResult opened = await client.CallToolAsync("ui_tool_open", new Dictionary<string, object?> { ["tool"] = "log" });
        Assert.That(TextOf(opened), Is.EqualTo("opened log"));
        CallToolResult refused = await client.CallToolAsync("ui_tool_open", new Dictionary<string, object?> { ["tool"] = "x" });
        Assert.That(refused.IsError, Is.True);
        Assert.That(TextOf(refused), Is.EqualTo("There is no tool x."));
        CallToolResult misspelled = await client.CallToolAsync("ui_tool_open", new Dictionary<string, object?> { ["tol"] = "log" });
        Assert.That(TextOf(misspelled), Does.Contain("no argument called tol"));
    }

    /// <summary>
    /// A port that is taken is said plainly; no other port is picked.
    /// </summary>
    [AvaloniaTest]
    public async Task ATakenPort_IsSaid_AndNoOtherIsPicked()
    {
        TcpListener other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        int port = ((IPEndPoint)other.LocalEndpoint).Port;
        string? said = null;
        try
        {
            await using AppMcpServer server = await AppMcpServer.StartAsync(new UiCommands(), port, "TestApp", "1.0", "A test.");
        }
        catch (InvalidOperationException ex)
        {
            said = ex.Message;
        }
        finally
        {
            other.Stop();
        }

        Assert.That(said, Does.Contain("port " + port).And.Contain("--mcp-port"));
    }

    /// <summary>
    /// The port on the command line wins over the app's own; text that is no port is refused.
    /// </summary>
    [Test]
    public void PortFrom_ReadsTheCommandLine()
    {
        Assert.That(AppMcpServer.PortFrom(Array.Empty<string>(), 5730), Is.EqualTo(5730));
        Assert.That(AppMcpServer.PortFrom(new[] { "--mcp-port=5800" }, 5730), Is.EqualTo(5800));
        Assert.That(AppMcpServer.PortFrom(new[] { "x", "--mcp-port", "5801" }, 5730), Is.EqualTo(5801));
        Assert.Throws<ArgumentException>(() => AppMcpServer.PortFrom(new[] { "--mcp-port=abc" }, 5730));
        Assert.Throws<ArgumentException>(() => AppMcpServer.PortFrom(new[] { "--mcp-port" }, 5730));
    }
}

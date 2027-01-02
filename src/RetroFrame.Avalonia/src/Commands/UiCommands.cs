//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia.Threading;

namespace RetroFrame.Avalonia.Commands;

/// <summary>
/// An app's named window actions (open a tool, close a tab, change the theme ...): one list used by the menu, the
/// buttons, the keys and the app's MCP server.
/// </summary>
/// <remarks>
/// <para><b>Why</b></para>
/// The UI style guide (section 13) asks for every window action to be a named command, ui.thing.verb, so that an MCP
/// client can do everything a person at the window can do. An action only a click handler knows about is out of its reach.
/// <para><b>Names</b></para>
/// A command is named with dots (ui.tool.open). Not every MCP client takes dots in a tool name, so there it is called
/// ui_tool_open; see <see cref="ToolName"/>.
/// <para><b>Thread</b></para>
/// Every command runs on the window's thread, whoever calls it.
/// </remarks>
public sealed class UiCommands
{
    private readonly List<UiCommand> _commands = new List<UiCommand>();
    private readonly Dispatcher _window;

    /// <summary>
    /// Initializes a new instance of the <see cref="UiCommands"/> class. Make it on the window's thread: that is the
    /// thread every command will run on.
    /// </summary>
    public UiCommands()
    {
        _window = Dispatcher.CurrentDispatcher;
        RunCommand = new FromWindow(this);
    }

    /// <summary>
    /// Runs one command.
    /// </summary>
    /// <param name="argument">
    /// The command's one argument, or null when it takes none.
    /// </param>
    /// <returns>
    /// What happened, in words or JSON, for the caller to read.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown, with a message fit to show, when the argument is wrong or the action is refused.
    /// </exception>
    public delegate string UiAction(string? argument);

    /// <summary>
    /// Hears that a command started from the window was refused.
    /// </summary>
    /// <param name="message">
    /// Why, fit to show in the frame's error strip.
    /// </param>
    public delegate void UiRefused(string message);

    /// <summary>
    /// Raised when a command run through <see cref="RunCommand"/> was refused. The caller of <see cref="Run"/> gets the
    /// exception instead.
    /// </summary>
    public event UiRefused? Refused;

    /// <summary>
    /// Gets every command, in the order they were added.
    /// </summary>
    public IReadOnlyList<UiCommand> All => _commands;

    /// <summary>
    /// Gets the command for menus, buttons and keys. Its parameter is a command name, with the argument after a space:
    /// <c>CommandParameter="ui.tool.open packets"</c>.
    /// </summary>
    public ICommand RunCommand { get; }

    /// <summary>
    /// Turns a command name into its MCP tool name, for example ui.tool.open into ui_tool_open.
    /// </summary>
    /// <param name="name">
    /// The command name.
    /// </param>
    /// <returns>
    /// The tool name.
    /// </returns>
    public static string ToolName(string name) => name.Replace('.', '_');

    /// <summary>
    /// Adds a command.
    /// </summary>
    /// <param name="command">
    /// The command.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a command of that name is already there.
    /// </exception>
    public void Add(UiCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (Find(command.Name) != null)
            throw new InvalidOperationException($"Two window commands are called {command.Name}.");
        _commands.Add(command);
    }

    /// <summary>
    /// Finds a command by its name or its MCP tool name.
    /// </summary>
    /// <param name="name">
    /// The name, ui.tool.open or ui_tool_open.
    /// </param>
    /// <returns>
    /// The command, or null when there is none.
    /// </returns>
    public UiCommand? Find(string name)
    {
        for (int i = 0; i < _commands.Count; i++)
        {
            if (_commands[i].Name == name || ToolName(_commands[i].Name) == name)
                return _commands[i];
        }

        return null;
    }

    /// <summary>
    /// Runs a command on the window's thread.
    /// </summary>
    /// <param name="name">
    /// The name, ui.tool.open or ui_tool_open.
    /// </param>
    /// <param name="argument">
    /// The command's argument, or null.
    /// </param>
    /// <returns>
    /// What happened.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no such command, the argument is wrong, or the action is refused.
    /// </exception>
    public string Run(string name, string? argument = null)
    {
        UiCommand command = Find(name) ?? throw new ArgumentException($"There is no window command called {name}.");
        if (command.ArgumentName != null && string.IsNullOrWhiteSpace(argument))
            throw new ArgumentException($"{command.Name} needs {command.ArgumentName}: {command.ArgumentHelp}");
        if (_window.CheckAccess())
            return command.Run(argument);
        return _window.Invoke(() => command.Run(argument));
    }

    private sealed class FromWindow : ICommand
    {
        private readonly UiCommands _owner;

        public FromWindow(UiCommands owner) => _owner = owner;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            string text = parameter as string ?? string.Empty;
            int space = text.IndexOf(' ');
            string name = space < 0 ? text : text.Substring(0, space);
            string? argument = space < 0 ? null : text.Substring(space + 1);
            try
            {
                _owner.Run(name, argument);
            }
            catch (ArgumentException ex) when (_owner.Refused != null)
            {
                _owner.Refused(ex.Message);
            }
        }
    }
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The one helper for every blocking window in every app: errors, confirmations, questions and the questions asked on
/// closing (UI style guide sections 6 and 7).
/// </summary>
/// <remarks>
/// Every window is blocking, has its owner, and is centred on it. The answer is the words of the button pressed, or
/// null when it was closed with Esc, its X or the way out. <see cref="Open"/> lists the windows open now, so an app's
/// MCP server can read them and press a button by its words; it never skips one.
/// </remarks>
public static class Dialogs
{
    private static readonly List<DialogWindow> s_open = new List<DialogWindow>();

    /// <summary>
    /// Gets the blocking windows open now, the newest last.
    /// </summary>
    public static IReadOnlyList<DialogWindow> Open => s_open;

    /// <summary>
    /// Shows a blocking window and waits for its answer.
    /// </summary>
    /// <param name="owner">
    /// The window it belongs to; it blocks this one and is centred on it.
    /// </param>
    /// <param name="request">
    /// What it asks.
    /// </param>
    /// <returns>
    /// The words of the button pressed; null for the way out, Esc or the window's X.
    /// </returns>
    public static async Task<string?> AskAsync(Window owner, DialogRequest request)
    {
        DialogWindow window = new DialogWindow(request);
        s_open.Add(window);
        string? answer = await window.ShowDialog<string?>(owner);
        return answer == request.Cancel ? null : answer;
    }

    /// <summary>
    /// Shows a blocking question that has no window to belong to, centred on the screen: for the questions an app asks
    /// at start, before its own window exists (a missing home folder).
    /// </summary>
    /// <param name="request">
    /// What it asks.
    /// </param>
    /// <returns>
    /// The words of the button pressed; null for the way out, Esc or the window's X.
    /// </returns>
    public static Task<string?> AskOnScreenAsync(DialogRequest request)
    {
        DialogWindow window = new DialogWindow(request)
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen,

            // With no owner it is the only window of the app, so it must be found in the taskbar.
            ShowInTaskbar = true,
        };
        TaskCompletionSource<string?> done = new TaskCompletionSource<string?>();
        window.Closed += (_, _) => done.TrySetResult(window.Answer == request.Cancel ? null : window.Answer);
        s_open.Add(window);
        window.Show();
        return done.Task;
    }

    /// <summary>
    /// Says that something failed: the error sign, what failed and what to do, and a Close button.
    /// </summary>
    /// <param name="owner">
    /// The window it belongs to.
    /// </param>
    /// <param name="appName">
    /// The app's name, the title.
    /// </param>
    /// <param name="heading">
    /// What failed: "The disk pack could not be opened.".
    /// </param>
    /// <param name="text">
    /// What to do about it.
    /// </param>
    /// <returns>
    /// A task that ends when it is closed.
    /// </returns>
    public static Task ShowErrorAsync(Window owner, string appName, string heading, string? text)
    {
        return AskAsync(owner, new DialogRequest { AppName = appName, Kind = DialogKind.Error, Heading = heading, Text = text, Cancel = "Close" });
    }

    /// <summary>
    /// Asks before something is done: one button that does it, and Cancel.
    /// </summary>
    /// <param name="owner">
    /// The window it belongs to.
    /// </param>
    /// <param name="request">
    /// The question; its first button is the action, the way out is Cancel unless it says otherwise.
    /// </param>
    /// <returns>
    /// True when the action was chosen.
    /// </returns>
    public static async Task<bool> ConfirmAsync(Window owner, DialogRequest request)
    {
        string? answer = await AskAsync(owner, request);
        return answer != null && request.Buttons.Count != 0 && answer == request.Buttons[0];
    }

    /// <summary>
    /// Asks for a text, such as a new name: a text box under the question, the text selected, and the main button
    /// waiting until something is typed.
    /// </summary>
    /// <param name="owner">
    /// The window it belongs to.
    /// </param>
    /// <param name="request">
    /// The question; its <see cref="DialogRequest.Input"/> is the starting text (null counts as empty) and its first
    /// button the action ("Rename", "Create").
    /// </param>
    /// <returns>
    /// The text typed, trimmed; null when the way out was chosen.
    /// </returns>
    public static async Task<string?> AskTextAsync(Window owner, DialogRequest request)
    {
        request.Input ??= string.Empty;
        DialogWindow window = new DialogWindow(request);
        s_open.Add(window);
        string? answer = await window.ShowDialog<string?>(owner);
        if (answer == null || answer == request.Cancel || request.Buttons.Count == 0 || answer != request.Buttons[0])
            return null;
        return window.InputText?.Trim();
    }

    /// <summary>
    /// Asks on closing what to do with unsaved things: <c>[Save all] [Don't save] [Cancel]</c>, or <c>[Save]</c> for one.
    /// </summary>
    /// <param name="owner">
    /// The window being closed.
    /// </param>
    /// <param name="appName">
    /// The app's name, the title.
    /// </param>
    /// <param name="unsaved">
    /// The things not saved, one line each.
    /// </param>
    /// <returns>
    /// What to do; Cancel closes nothing.
    /// </returns>
    public static async Task<ExitAnswer> AskSaveBeforeClosingAsync(Window owner, string appName, IReadOnlyList<string> unsaved)
    {
        string save = unsaved.Count == 1 ? "Save" : "Save all";
        string? answer = await AskAsync(owner, new DialogRequest
        {
            AppName = appName,
            Kind = DialogKind.Question,
            Heading = unsaved.Count == 1 ? "Save changes before closing?" : "Save " + unsaved.Count + " changes before closing?",
            Text = "What is not saved is lost when the window closes.",
            Items = unsaved,
            Buttons = new[] { save, "Don't save" },
        });
        if (answer == save)
            return ExitAnswer.Save;
        return answer == "Don't save" ? ExitAnswer.DontSave : ExitAnswer.Cancel;
    }

    /// <summary>
    /// Asks on closing while a machine runs: "Stop it and close?", <c>[Stop and close] [Cancel]</c>, danger style.
    /// </summary>
    /// <param name="owner">
    /// The window being closed.
    /// </param>
    /// <param name="appName">
    /// The app's name, the title.
    /// </param>
    /// <param name="machine">
    /// The machine that runs.
    /// </param>
    /// <returns>
    /// True to stop it and close; false closes nothing.
    /// </returns>
    public static Task<bool> AskStopBeforeClosingAsync(Window owner, string appName, string machine)
    {
        return ConfirmAsync(owner, new DialogRequest
        {
            AppName = appName,
            Kind = DialogKind.Question,
            Heading = "Stop " + machine + " and close?",
            Text = "The machine stops at once; what it has not written to its disks is lost.",
            Buttons = new[] { "Stop and close" },
            Danger = true,
        });
    }

    /// <summary>
    /// Takes a closed window off <see cref="Open"/>.
    /// </summary>
    /// <param name="window">
    /// The window that closed.
    /// </param>
    internal static void Forget(DialogWindow window)
    {
        s_open.Remove(window);
    }
}

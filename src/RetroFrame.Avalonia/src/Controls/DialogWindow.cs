//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// One blocking window of the dialog helper. Made by <see cref="Dialogs"/>; an app does not build one itself.
/// </summary>
/// <remarks>
/// <para><b>Look (UI style guide section 7, approved 2026-12-02)</b></para>
/// 460 wide: a line icon 32 in size at the left; to its right the question (15, semibold), one plain sentence (13) and,
/// when several things are named, a boxed list, which scrolls when it is long; then a line and the buttons at the bottom right, main action first
/// (section 6). Margin 16. The title is the app name. Enter presses the main button, Esc and the window's X the way
/// out. An app's MCP server finds the open ones in <see cref="Dialogs.Open"/> and presses a button by its words.
/// </remarks>
public sealed class DialogWindow : Window
{
    /// <summary>
    /// The width of every blocking window.
    /// </summary>
    public const double DialogWidth = 460;

    /// <summary>
    /// The height at which the boxed list starts to scroll: about 14 lines.
    /// </summary>
    public const double ListMaxHeight = 280;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly TextBox? _input;
    private readonly string? _cancel;

    /// <summary>
    /// Initializes a new instance of the <see cref="DialogWindow"/> class.
    /// </summary>
    /// <param name="request">
    /// What the window asks.
    /// </param>
    internal DialogWindow(DialogRequest request)
    {
        Kind = request.Kind;
        Heading = request.Heading;
        Text = request.Text;
        _cancel = request.Cancel;
        Title = request.AppName;
        Width = DialogWidth;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Path icon = LineIcons.Make(Kind switch
        {
            DialogKind.Delete => LineIcons.Bin,
            DialogKind.Error => LineIcons.ErrorSign,
            DialogKind.Information => LineIcons.InfoSign,
            _ => LineIcons.WarningSign,
        });
        icon.Classes.Add(Kind switch
        {
            DialogKind.Delete or DialogKind.Error => "fault-icon",
            DialogKind.Information => "accent-icon",
            _ => "warning-icon",
        });
        Viewbox iconBox = new Viewbox { Child = icon, Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Top, Name = "DialogIcon" };

        TextBlock heading = new TextBlock { Text = Heading, FontSize = 15, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Name = "DialogHeading" };
        StackPanel words = new StackPanel { Spacing = 6 };
        words.Children.Add(heading);
        if (!string.IsNullOrEmpty(Text))
        {
            SelectableTextBlock text = new SelectableTextBlock { Text = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap, Name = "DialogText" };
            text.Classes.Add("secondary");
            words.Children.Add(text);
        }

        if (request.Items != null && request.Items.Count != 0)
        {
            // Every line is there to be read before the answer: a long one wraps, and a long list scrolls in its box, so
            // the buttons stay on the screen.
            StackPanel list = new StackPanel { Spacing = 2 };
            for (int i = 0; i < request.Items.Count; i++)
                list.Children.Add(new TextBlock { Text = request.Items[i], FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 12, 0) });
            ScrollViewer scroll = new ScrollViewer { Content = list, MaxHeight = ListMaxHeight, AllowAutoHide = false, Name = "DialogListScroll" };
            AutomationProperties.SetName(scroll, "List");

            // Tab stops at the list only when there is something to scroll.
            scroll.PropertyChanged += (_, e) =>
            {
                if (e.Property == ScrollViewer.ExtentProperty || e.Property == ScrollViewer.ViewportProperty)
                    scroll.Focusable = scroll.Extent.Height > scroll.Viewport.Height;
            };

            // A scroll viewer knows only Page Up and Page Down by itself.
            scroll.KeyDown += (_, e) =>
            {
                e.Handled = true;
                switch (e.Key)
                {
                    case Key.Home: scroll.ScrollToHome(); break;
                    case Key.End: scroll.ScrollToEnd(); break;
                    case Key.Up: scroll.LineUp(); break;
                    case Key.Down: scroll.LineDown(); break;
                    default: e.Handled = false; break;
                }
            };
            Border box = new Border { Child = scroll, Name = "DialogList", Margin = new Thickness(0, 6, 0, 0) };
            box.Classes.Add("dialog-list");
            words.Children.Add(box);
        }

        if (request.Code != null)
        {
            SelectableTextBlock code = new SelectableTextBlock
            {
                Text = request.Code,
                FontFamily = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, Liberation Mono, Noto Sans Mono, Adwaita Mono, Ubuntu Mono, monospace"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
            };
            Border codeBox = new Border { Child = code, Name = "DialogCode", Margin = new Thickness(0, 6, 0, 0) };
            codeBox.Classes.Add("dialog-list");
            words.Children.Add(codeBox);
        }

        if (request.Input != null)
        {
            _input = new TextBox { Text = request.Input, Name = "DialogInput", Margin = new Thickness(0, 6, 0, 0) };
            AutomationProperties.SetName(_input, Heading);
            words.Children.Add(_input);
        }

        Grid top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 16, Margin = new Thickness(16) };
        Grid.SetColumn(words, 1);
        top.Children.Add(iconBox);
        top.Children.Add(words);

        // Main action first, right-aligned, Windows order on every system (section 6).
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(16, 12) };
        for (int i = 0; i < request.Buttons.Count; i++)
            MakeButton(request.Buttons[i], i == 0, i == 0 && (Kind == DialogKind.Delete || request.Danger));
        if (request.Cancel != null)
        {
            Button cancel = MakeButton(request.Cancel, request.Buttons.Count == 0, false);
            cancel.IsCancel = true;
        }

        // Another button than the main action may take Enter, as the safe choice; a name that matches no button is a
        // mistake in the app and fails at once rather than leaving Enter doing nothing.
        if (request.EnterButton != null)
        {
            bool found = false;
            for (int i = 0; i < _buttons.Count; i++)
            {
                bool enter = string.Equals((string)_buttons[i].Content!, request.EnterButton, StringComparison.OrdinalIgnoreCase);
                _buttons[i].IsDefault = enter;
                found |= enter;
            }

            if (!found)
                throw new ArgumentException("No button reads \"" + request.EnterButton + "\".", nameof(request));
        }

        Border bottom = new Border { Child = row };
        bottom.Classes.Add("dialog-buttons");

        DockPanel root = new DockPanel();
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(bottom);
        root.Children.Add(top);
        Content = root;

        if (_input != null)
        {
            // The main button waits until a name is typed; the text starts selected, so typing replaces it.
            Button main = _buttons[0];
            main.IsEnabled = !string.IsNullOrWhiteSpace(_input.Text);
            _input.TextChanged += (_, _) => main.IsEnabled = !string.IsNullOrWhiteSpace(_input.Text);
            Opened += (_, _) =>
            {
                _input.Focus();
                _input.SelectAll();
            };
        }

        Button MakeButton(string words2, bool main, bool danger)
        {
            Button b = new Button { Content = words2, Name = "Dialog_" + words2, IsDefault = main };
            if (main)
                b.Classes.Add(danger ? "danger" : "accent");
            AutomationProperties.SetName(b, words2);
            b.Click += (_, _) =>
            {
                Answer = words2;
                Close(words2);
            };
            _buttons.Add(b);
            row.Children.Add(b);
            return b;
        }
    }

    /// <summary>
    /// Gets what the window is about.
    /// </summary>
    public DialogKind Kind { get; }

    /// <summary>
    /// Gets the question or statement.
    /// </summary>
    public string Heading { get; }

    /// <summary>
    /// Gets the plain sentence under it; may be empty.
    /// </summary>
    public string? Text { get; }

    /// <summary>
    /// Gets the words of the buttons, main action first.
    /// </summary>
    public IReadOnlyList<string> ButtonWords
    {
        get
        {
            List<string> words = new List<string>(_buttons.Count);
            for (int i = 0; i < _buttons.Count; i++)
                words.Add((string)_buttons[i].Content!);
            return words;
        }
    }

    /// <summary>
    /// Gets or sets the text in the text box (for an app's MCP server); null when the window has none.
    /// </summary>
    public string? InputText
    {
        get => _input?.Text;
        set
        {
            if (_input == null)
                throw new InvalidOperationException("This window has no text box.");
            _input.Text = value;
        }
    }

    /// <summary>
    /// Presses a button by its words, as a person would (for an app's MCP server).
    /// </summary>
    /// <param name="words">
    /// The words on the button, case not counted.
    /// </param>
    /// <returns>
    /// True when there was such a button.
    /// </returns>
    public bool Press(string words)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            string label = (string)_buttons[i].Content!;
            if (string.Equals(label, words, StringComparison.OrdinalIgnoreCase))
            {
                // As a person: a button that waits for a name cannot be pressed yet.
                if (!_buttons[i].IsEnabled)
                    return false;
                Answer = label;
                Close(label);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the words of the button that closed the window; null while open, or when closed another way.
    /// </summary>
    internal string? Answer { get; private set; }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        Dialogs.Forget(this);
        base.OnClosed(e);
    }
}

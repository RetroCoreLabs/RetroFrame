//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The theme picker of every Retro app: a palette icon button for the bottom row that opens the picker pop-up.
/// </summary>
/// <remarks>
/// <para><b>Look and behaviour (UI style guide section 9, "The theme picker")</b></para>
/// The button is a 16 px palette in lines with the tooltip "Theme", pressed while the pop-up is open. The pop-up is
/// 420 wide with its bottom-left corner above the button, corner 10, 1 px border and a shadow. Inside:
///  - the small label "Appearance".
///  - three mode buttons, Light (sun), Dark (moon) and Follow Windows (monitor); the chosen one has an accent border
///    and an accent icon.
///  - a line, then two columns, "Light theme" and "Dark theme", each a plain list of names with one selected. The
///    column in use has an accent "Active" badge and its selected name has a check mark.
/// A click applies and saves at once. The pop-up stays open to try several, and closes on Esc, a click outside or
/// the button again. Arrow keys move through a list; Enter or Space picks. Hover does not preview.
/// <para><b>Built in code</b></para>
/// The whole control is built in C# so an app needs nothing but <c>new ThemePickerButton()</c> or the XAML tag;
/// colours come from the theme through <c>DynamicResource</c> and the classes in RetroFrame.axaml.
/// </remarks>
public sealed class ThemePickerButton : UserControl
{
    private readonly ToggleButton _button;
    private readonly ThemeChoices _choices;
    private readonly Popup _popup;

    /// <summary>
    /// Occurs when "+ New theme" or "Edit themes..." is clicked in the pop-up; the app opens Settings at Appearance,
    /// where the theme editor is.
    /// </summary>
    public event ThemeChoices.EditThemes? EditThemesRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemePickerButton"/> class.
    /// </summary>
    public ThemePickerButton()
    {
        _button = new ToggleButton { Content = LineIcons.Make(LineIcons.Palette), Name = "ThemeButton" };
        _button.Classes.Add("icon");
        ToolTip.SetTip(_button, "Theme");
        AutomationProperties.SetName(_button, "Theme");

        _choices = new ThemeChoices();
        ThemeChoices choices = _choices;

        // "+ New theme" and "Edit themes...": the pop-up closes and the app opens its theme editor.
        choices.EditThemesRequested += () =>
        {
            Close();
            EditThemesRequested?.Invoke();
        };

        TextBlock label = new TextBlock { Text = "Appearance", FontSize = 11 };
        label.Classes.Add("muted");

        StackPanel body = new StackPanel { Spacing = 12 };
        body.Children.Add(label);
        body.Children.Add(choices);

        // With all the dark themes the tiles are taller than a small screen, so the inside scrolls.
        ScrollViewer scroll = new ScrollViewer { Content = body, MaxHeight = 560, Name = "ThemePickerScroll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Border panel = new Border { Width = 420, Child = scroll, Name = "ThemePickerPanel" };
        panel.Classes.Add("popup-panel");

        _popup = new Popup
        {
            Child = panel,
            PlacementTarget = _button,
            Placement = PlacementMode.TopEdgeAlignedLeft,
            VerticalOffset = -4,
            IsLightDismissEnabled = true,
        };

        // The button and the pop-up stay in step: the button opens and closes it, and a click outside or Esc
        // closes it and lifts the button.
        _button.IsCheckedChanged += OnButtonChecked;
        _popup.Closed += OnPopupClosed;
        panel.KeyDown += OnPanelKeyDown;

        Panel root = new Panel();
        root.Children.Add(_button);
        root.Children.Add(_popup);
        Content = root;
    }

    /// <summary>
    /// Gets the theme choices inside the pop-up; set their <see cref="ThemeChoices.PickTheme"/> and
    /// <see cref="ThemeChoices.PickMode"/> to run the app's own commands.
    /// </summary>
    public ThemeChoices Choices => _choices;

    /// <summary>
    /// Gets a value indicating whether the pop-up is open.
    /// </summary>
    public bool IsOpen => _popup.IsOpen;

    /// <summary>
    /// Opens the pop-up (the <c>ui.theme.picker open</c> command).
    /// </summary>
    public void Open()
    {
        _button.IsChecked = true;
    }

    /// <summary>
    /// Closes the pop-up (the <c>ui.theme.picker close</c> command).
    /// </summary>
    public void Close()
    {
        _button.IsChecked = false;
    }

    private void OnButtonChecked(object? sender, RoutedEventArgs e)
    {
        _popup.IsOpen = _button.IsChecked == true;
    }

    private void OnPopupClosed(object? sender, System.EventArgs e)
    {
        _button.IsChecked = false;
    }

    private void OnPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            _button.Focus();
            e.Handled = true;
        }
    }
}

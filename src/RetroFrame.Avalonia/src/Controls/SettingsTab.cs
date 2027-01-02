//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The settings of an app as one ready-made page: the list of sections on the left, the chosen one on the right, Save
/// and Cancel below.
/// </summary>
/// <remarks>
/// <para><b>Rules it keeps (UI style guide section 4)</b></para>
/// What it draws:
///  - Appearance is the first section (themes and "Coloured icons", which apply at once and save themselves), then the
///    app's <see cref="Sections"/>, and About is always the last.
///  - <see cref="RestartMessage"/> is said in a bar at the top, <see cref="ErrorMessage"/> in a red strip.
///  - Save and Cancel are at the bottom right; they are not there in an app with nothing that waits for Save.
/// The app does the saving: all of it or none, and on failure it sets <see cref="ErrorMessage"/> and keeps the changes.
/// It also asks before the tab closes with unsaved changes (<see cref="PageTabs"/> MayClose).
/// </remarks>
public sealed class SettingsTab : UserControl
{
    /// <summary>
    /// The name of the first section.
    /// </summary>
    public const string AppearanceTitle = "Appearance";

    /// <summary>
    /// The name of the last section.
    /// </summary>
    public const string AboutTitle = "About";

    /// <summary>
    /// Defines the <see cref="AppearanceExtra"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> AppearanceExtraProperty =
        AvaloniaProperty.Register<SettingsTab, object?>(nameof(AppearanceExtra));

    /// <summary>
    /// Defines the <see cref="About"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> AboutProperty =
        AvaloniaProperty.Register<SettingsTab, string?>(nameof(About));

    /// <summary>
    /// Defines the <see cref="AboutPage"/> property.
    /// </summary>
    public static readonly StyledProperty<AboutPage?> AboutPageProperty =
        AvaloniaProperty.Register<SettingsTab, AboutPage?>(nameof(AboutPage));

    /// <summary>
    /// Defines the <see cref="SelectedSection"/> property.
    /// </summary>
    public static readonly StyledProperty<string> SelectedSectionProperty =
        AvaloniaProperty.Register<SettingsTab, string>(nameof(SelectedSection), AppearanceTitle, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="RestartMessage"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> RestartMessageProperty =
        AvaloniaProperty.Register<SettingsTab, string?>(nameof(RestartMessage));

    /// <summary>
    /// Defines the <see cref="ErrorMessage"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<SettingsTab, string?>(nameof(ErrorMessage), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="SaveCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> SaveCommandProperty =
        AvaloniaProperty.Register<SettingsTab, ICommand?>(nameof(SaveCommand));

    /// <summary>
    /// Defines the <see cref="CancelCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> CancelCommandProperty =
        AvaloniaProperty.Register<SettingsTab, ICommand?>(nameof(CancelCommand));

    private readonly ListBox _list;
    private readonly TextBlock _title;
    private readonly ContentControl _shown;
    private readonly ScrollViewer _scroll;
    private readonly Border _column;
    private readonly Border _restart;
    private readonly TextBlock _restartText;
    private readonly Border _error;
    private readonly SelectableTextBlock _errorText;
    private readonly StackPanel _buttons;
    private readonly SettingsSection _appearance;
    private readonly SettingsSection _about;
    private readonly ContentControl _aboutPlace;
    private readonly SelectableTextBlock _aboutText;
    private readonly ThemeChoices _choices;
    private readonly ThemeEditor _editor;
    private readonly TabLookChoices _tabLook;
    private readonly ColouredIconsCheckBox _icons;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsTab"/> class.
    /// </summary>
    public SettingsTab()
    {
        _restartText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        _restart = new Border { Name = "SettingsRestart", Child = _restartText, IsVisible = false, Margin = new Thickness(0, 0, 0, 12) };
        _restart.Classes.Add("warning-strip");

        _errorText = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        _errorText.Classes.Add("fault-text");
        Button dismiss = new Button { Name = "SettingsDismiss", Content = "Dismiss", Margin = new Thickness(12, 0, 0, 0) };
        dismiss.Click += (_, _) => SetCurrentValue(ErrorMessageProperty, null);
        Grid errorRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(dismiss, 1);
        errorRow.Children.Add(_errorText);
        errorRow.Children.Add(dismiss);
        _error = new Border { Name = "SettingsError", Child = errorRow, IsVisible = false, Margin = new Thickness(0, 0, 0, 12) };
        _error.Classes.Add("error-strip");

        // Themes and the coloured icons, then what the app adds (text size, zoom).
        ContentControl extra = new ContentControl();
        extra[!ContentProperty] = this[!AppearanceExtraProperty];
        TextBlock note = new TextBlock { Text = "The theme and the icons change at once and are remembered." };
        note.Classes.Add("help");
        StackPanel appearance = new StackPanel { Spacing = 12 };
        _choices = new ThemeChoices { MaxWidth = ThemeChoices.SideBySideWidth, HorizontalAlignment = HorizontalAlignment.Stretch };
        appearance.Children.Add(_choices);
        _icons = new ColouredIconsCheckBox();
        appearance.Children.Add(_icons);

        // Tab style (guide section 1): two lines by default, or card. Applies at once and saves itself, like the theme.
        _tabLook = new TabLookChoices { Name = "TabLookChoices" };
        appearance.Children.Add(_tabLook);
        appearance.Children.Add(note);
        appearance.Children.Add(extra);

        // The user's own themes; shown only when the app keeps a themes folder. Picking one to change goes through
        // the same hook as picking a theme in the lists.
        _editor = new ThemeEditor();
        _editor.PickTheme = id =>
        {
            if (_choices.PickTheme != null)
                _choices.PickTheme(id);
            else
                ThemeManager.Instance.Apply(id);
        };
        appearance.Children.Add(_editor);

        // The user's own set of the app's colours (section 18); shown only when the app registered colours.
        appearance.Children.Add(new AppColoursEditor { Name = "AppColoursEditor" });

        // "+ New theme" and "Edit themes..." in the tiles bring the editor into view, with its New button focused.
        _choices.EditThemesRequested += () =>
        {
            _editor.BringIntoView();
            _editor.FocusNew();
        };
        _appearance = new SettingsSection { Title = AppearanceTitle, Content = appearance };

        SelectableTextBlock about = new SelectableTextBlock { Name = "SettingsAbout", TextWrapping = TextWrapping.Wrap };
        about[!TextBlock.TextProperty] = this[!AboutProperty];
        _aboutText = about;
        _aboutPlace = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = about };
        _about = new SettingsSection { Title = AboutTitle, Content = _aboutPlace };

        _list = new ListBox { Name = "SettingsSections", Width = 180, VerticalAlignment = VerticalAlignment.Stretch };
        AutomationProperties.SetName(_list, "Settings sections");
        _list.SelectionChanged += OnSectionPicked;

        _title = new TextBlock { Name = "SettingsTitle" };
        _title.Classes.Add("section");
        _shown = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        DockPanel inside = new DockPanel { VerticalSpacing = 12 };
        DockPanel.SetDock(_title, Dock.Top);
        inside.Children.Add(_title);
        inside.Children.Add(_shown);
        Border card = new Border { Child = inside };
        card.Classes.Add("card");

        // The space on the right keeps the scroll bar off the card's edge.
        _column = new Border { Child = card };
        _scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _column };
        Grid middle = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,16,*") };
        Grid.SetColumn(_scroll, 2);
        middle.Children.Add(_list);
        middle.Children.Add(_scroll);

        // Main action first, right-aligned (section 6).
        Button save = new Button { Name = "SettingsSave", Content = "Save", IsDefault = true };
        save.Classes.Add("accent");
        save[!Button.CommandProperty] = this[!SaveCommandProperty];
        Button cancel = new Button { Name = "SettingsCancel", Content = "Cancel", IsCancel = true };
        cancel[!Button.CommandProperty] = this[!CancelCommandProperty];
        _buttons = new StackPanel { Name = "SettingsButtons", Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 12, Margin = new Thickness(0, 16, 0, 0), IsVisible = false };
        _buttons.Children.Add(save);
        _buttons.Children.Add(cancel);

        DockPanel root = new DockPanel();
        DockPanel.SetDock(_restart, Dock.Top);
        DockPanel.SetDock(_error, Dock.Top);
        DockPanel.SetDock(_buttons, Dock.Bottom);
        root.Children.Add(_restart);
        root.Children.Add(_error);
        root.Children.Add(_buttons);
        root.Children.Add(middle);
        base.Content = root;

        Sections.CollectionChanged += OnSectionsChanged;
        ShowList();
    }

    /// <summary>
    /// Gets the app's own sections, shown between Appearance and About.
    /// </summary>
    [Content]
    public AvaloniaList<SettingsSection> Sections { get; } = new AvaloniaList<SettingsSection>();

    /// <summary>
    /// Gets or sets what the app adds at the end of Appearance (text size, zoom); null adds nothing.
    /// </summary>
    public object? AppearanceExtra
    {
        get => GetValue(AppearanceExtraProperty);
        set => SetValue(AppearanceExtraProperty, value);
    }

    /// <summary>
    /// Gets the theme choices in Appearance; set their <see cref="ThemeChoices.PickTheme"/> and
    /// <see cref="ThemeChoices.PickMode"/> to run the app's own commands.
    /// </summary>
    public ThemeChoices ThemeChoices => _choices;

    /// <summary>
    /// Gets the editor of the user's own themes in Appearance.
    /// </summary>
    public ThemeEditor ThemeEditor => _editor;

    /// <summary>
    /// Gets the "Coloured icons" box in Appearance; set its <see cref="ColouredIconsCheckBox.PickColouredIcons"/> to
    /// run the app's own command.
    /// </summary>
    public ColouredIconsCheckBox ColouredIconsBox => _icons;

    /// <summary>
    /// Gets the Tab style choice in Appearance: two lines or card, shared by every tab strip. Set its
    /// <see cref="TabLookChoices.PickTabLook"/> to run the app's own command.
    /// </summary>
    public TabLookChoices TabLookChoices => _tabLook;

    /// <summary>
    /// Gets or sets the version information in About, one fact a line. Not shown when there is an <see cref="AboutPage"/>.
    /// </summary>
    public string? About
    {
        get => GetValue(AboutProperty);
        set => SetValue(AboutProperty, value);
    }

    /// <summary>
    /// Gets or sets a page with icon, version and credits for About; null shows the plain text of <see cref="About"/>.
    /// </summary>
    public AboutPage? AboutPage
    {
        get => GetValue(AboutPageProperty);
        set => SetValue(AboutPageProperty, value);
    }

    /// <summary>
    /// Gets or sets the name of the section showing.
    /// </summary>
    public string SelectedSection
    {
        get => GetValue(SelectedSectionProperty);
        set => SetValue(SelectedSectionProperty, value);
    }

    /// <summary>
    /// Gets or sets what needs a restart ("Restart the machine to apply"); null or empty hides the bar.
    /// </summary>
    public string? RestartMessage
    {
        get => GetValue(RestartMessageProperty);
        set => SetValue(RestartMessageProperty, value);
    }

    /// <summary>
    /// Gets or sets what went wrong with a save; null or empty hides the strip. Its Dismiss button empties it.
    /// </summary>
    public string? ErrorMessage
    {
        get => GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    /// <summary>
    /// Gets or sets the command that saves; null with no <see cref="CancelCommand"/> hides the buttons.
    /// </summary>
    public ICommand? SaveCommand
    {
        get => GetValue(SaveCommandProperty);
        set => SetValue(SaveCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the command that throws the changes away.
    /// </summary>
    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedSectionProperty)
        {
            ShowSection();
        }
        else if (change.Property == AboutPageProperty)
        {
            _aboutPlace.Content = (object?)AboutPage ?? _aboutText;
        }
        else if (change.Property == RestartMessageProperty)
        {
            _restartText.Text = RestartMessage;
            _restart.IsVisible = !string.IsNullOrEmpty(RestartMessage);
        }
        else if (change.Property == ErrorMessageProperty)
        {
            _errorText.Text = ErrorMessage;
            _error.IsVisible = !string.IsNullOrEmpty(ErrorMessage);
        }
        else if (change.Property == SaveCommandProperty || change.Property == CancelCommandProperty)
        {
            _buttons.IsVisible = SaveCommand != null || CancelCommand != null;
        }
    }

    private void OnSectionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ShowList();
    }

    private void ShowList()
    {
        List<SettingsSection> all = new List<SettingsSection>(Sections.Count + 2);
        all.Add(_appearance);
        for (int i = 0; i < Sections.Count; i++)
            all.Add(Sections[i]);
        all.Add(_about);
        string chosen = SelectedSection;
        _list.ItemsSource = all;
        SetCurrentValue(SelectedSectionProperty, chosen);
        ShowSection();
    }

    private void ShowSection()
    {
        // Set before the app's sections are there (XAML sets the properties first): the list shows it when it comes.
        if (_list.ItemsSource is not List<SettingsSection> all)
            return;
        SettingsSection show = _appearance;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Title == SelectedSection)
                show = all[i];
        }

        // A list or a table gets the whole page; anything else is a column that is easy to read, and the page scrolls.
        _scroll.VerticalScrollBarVisibility = show.Fill ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        _column.MaxWidth = show.Fill ? double.PositiveInfinity : 736;
        _column.Padding = new Thickness(0, 0, show.Fill ? 0 : 16, 0);
        _column.HorizontalAlignment = show.Fill ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
        _column.VerticalAlignment = show.Fill ? VerticalAlignment.Stretch : VerticalAlignment.Top;
        _title.Text = show.Title;
        _shown.Content = show.Content;
        _list.SelectedItem = show;
    }

    private void OnSectionPicked(object? sender, SelectionChangedEventArgs e)
    {
        // Only a person's click: ShowSection puts the mark on the section it already shows.
        if (_list.SelectedItem is SettingsSection section && !ReferenceEquals(section.Content, _shown.Content))
            SetCurrentValue(SelectedSectionProperty, section.Title);
    }
}

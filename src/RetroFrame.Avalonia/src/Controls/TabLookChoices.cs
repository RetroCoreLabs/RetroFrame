//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The Tab style setting in Settings, Appearance: two picture choices, two lines or card, each with a line saying what
/// it is (UI style guide section 1). A click applies at once and saves itself, like the theme.
/// </summary>
/// <remarks>
/// The two choices wrap, so in the smallest settings window the second goes under the first instead of being cut off.
/// </remarks>
public sealed class TabLookChoices : UserControl
{
    private readonly Button _twoLines;
    private readonly Button _card;

    // The width of a choice when there is room.
    private const double ChoiceWidth = 180;

    /// <summary>
    /// Initializes a new instance of the <see cref="TabLookChoices"/> class.
    /// </summary>
    public TabLookChoices()
    {
        _twoLines = Choice("TabLookTwoLines", "Two lines", "The name, with a detail line under it, such as a connection's speed.", TabLook.TwoLines, true);
        _card = Choice("TabLookCard", "Card", "The icon and the name on one line. More tabs fit.", TabLook.Card, false);
        TextBlock heading = new TextBlock { Text = "Tab style", FontSize = 11 };
        heading.Classes.Add("secondary");
        WrapPanel choices = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 8, LineSpacing = 8 };
        choices.Children.Add(_twoLines);
        choices.Children.Add(_card);
        StackPanel body = new StackPanel { Spacing = 6 };
        body.Children.Add(heading);
        body.Children.Add(choices);
        Content = body;
        Show();
    }

    /// <summary>
    /// What a click on a choice does.
    /// </summary>
    /// <param name="look">
    /// The look picked.
    /// </param>
    public delegate void TabLookPicked(TabLook look);

    /// <summary>
    /// Gets or sets what a click does, for an app that runs its own named command (UI style guide section 13, for
    /// example ui.tabs.style); null changes and saves the setting directly.
    /// </summary>
    public TabLookPicked? PickTabLook { get; set; }

    /// <inheritdoc/>
    /// <remarks>
    /// Each choice is 180 wide when there is room, and as wide as the space given when there is not, its text wrapping
    /// (RetroTerm's smallest settings window gives the card 139).
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? ChoiceWidth : System.Math.Floor(System.Math.Min(ChoiceWidth, availableSize.Width - 1));
        width = System.Math.Max(40, width);
        _twoLines.Width = width;
        _card.Width = width;
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied -= OnApplied;
        ThemeManager.Instance.Applied += OnApplied;
        Show();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.Applied -= OnApplied;
        base.OnDetachedFromVisualTree(e);
    }

    // One choice: a tiny picture of two tabs in that look, its name and a line saying what it is.
    private Button Choice(string id, string name, string help, TabLook look, bool twoLines)
    {
        StackPanel picture = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Height = 30 };
        picture.Children.Add(MiniTab(twoLines, true));
        picture.Children.Add(MiniTab(twoLines, false));
        TextBlock title = new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        TextBlock line = new TextBlock { Text = help, FontSize = 11, TextWrapping = TextWrapping.Wrap };
        line.Classes.Add("secondary");
        StackPanel content = new StackPanel { Spacing = 4 };
        content.Children.Add(picture);
        content.Children.Add(title);
        content.Children.Add(line);
        Button b = new Button { Content = content, Name = id, Width = ChoiceWidth, MinWidth = 0, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        b.Classes.Add("list-choice");
        AutomationProperties.SetName(b, name);
        ToolTip.SetTip(b, help);
        b.Click += (_, _) => Choose(look);
        return b;
    }

    // A tab in the picture: an icon square and a name bar, with a detail bar under it in the two-line look. The colours
    // are the theme's own, so the picture follows the theme in use.
    private static Control MiniTab(bool twoLines, bool chosen)
    {
        Border icon = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(twoLines ? 3 : 1), VerticalAlignment = VerticalAlignment.Center };
        icon[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(chosen ? "UiAccentBrush" : "UiTextSecondaryBrush");
        Border name = new Border { Width = 26, Height = 4, CornerRadius = new CornerRadius(2) };
        name[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("UiTextBrush");
        StackPanel lines = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        lines.Children.Add(name);
        if (twoLines)
        {
            Border detail = new Border { Width = 18, Height = 3, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left };
            detail[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("UiTextSecondaryBrush");
            lines.Children.Add(detail);
        }

        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(icon);
        row.Children.Add(lines);
        Border tab = new Border { Child = row, Padding = new Thickness(5, 3), CornerRadius = new CornerRadius(4, 4, 0, 0), BorderThickness = new Thickness(1, 1, 1, 0) };
        tab[!Border.BorderBrushProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(chosen ? "UiLineStrongBrush" : "UiLineBrush");
        tab[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(chosen ? "UiPanelBrush" : "UiWindowBrush");
        return tab;
    }

    private void Choose(TabLook look)
    {
        if (PickTabLook != null)
            PickTabLook(look);
        else
            ThemeManager.Instance.SetTabLook(look);
        Show();
    }

    private void OnApplied(string themeId)
    {
        Show();
    }

    private void Show()
    {
        bool card = ThemeManager.Instance.TabLook == TabLook.Card;
        _twoLines.Classes.Set("chosen", !card);
        _card.Classes.Set("chosen", card);
    }
}

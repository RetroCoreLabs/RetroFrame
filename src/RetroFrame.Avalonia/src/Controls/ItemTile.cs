//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// An item's icon on its tinted tile, with a status dot in the corner. Used in side panels, cards and page headings.
/// </summary>
/// <remarks>
/// UI style guide section 9, item colours: the tile is 24 square with corner 6, the item colour at about 15%, and the
/// icon is drawn in the full colour. With the setting "Coloured icons" off, or with no <see cref="Kind"/> and no <see cref="Colour"/>, the same icon
/// is drawn in the text colour with no tile. It follows theme and setting changes while it is on screen.
/// </remarks>
public sealed class ItemTile : Panel
{
    /// <summary>
    /// The width and height of the tile.
    /// </summary>
    public const double TileSize = 24;

    /// <summary>
    /// Defines the <see cref="Kind"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemKind> KindProperty =
        AvaloniaProperty.Register<ItemTile, ItemKind>(nameof(Kind));

    /// <summary>
    /// Defines the <see cref="Colour"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemColour> ColourProperty =
        AvaloniaProperty.Register<ItemTile, ItemColour>(nameof(Colour));

    /// <summary>
    /// Defines the <see cref="Icon"/> property.
    /// </summary>
    public static readonly StyledProperty<string> IconProperty =
        AvaloniaProperty.Register<ItemTile, string>(nameof(Icon), string.Empty);

    /// <summary>
    /// Defines the <see cref="Status"/> property.
    /// </summary>
    public static readonly StyledProperty<ItemStatus> StatusProperty =
        AvaloniaProperty.Register<ItemTile, ItemStatus>(nameof(Status));

    /// <summary>
    /// Defines the <see cref="ShowStatus"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> ShowStatusProperty =
        AvaloniaProperty.Register<ItemTile, bool>(nameof(ShowStatus), true);

    private readonly Border _tile;
    private readonly Ellipse _dot;
    private Path? _icon;

    /// <summary>
    /// Initializes a new instance of the <see cref="ItemTile"/> class.
    /// </summary>
    public ItemTile()
    {
        Width = TileSize;
        Height = TileSize;
        VerticalAlignment = VerticalAlignment.Center;
        _tile = new Border { CornerRadius = new CornerRadius(6) };
        _tile.Classes.Add("item-tile");
        _dot = new Ellipse { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, -2, -2), IsVisible = false };
        _dot.Classes.Add("status-dot");
        _dot.Classes.Add("tile-dot");
        Children.Add(_tile);
        Children.Add(_dot);
    }

    /// <summary>
    /// Gets or sets the colour of the icon when it has no <see cref="Kind"/>, for a row that is not a thing but a choice.
    /// </summary>
    public ItemColour Colour
    {
        get => GetValue(ColourProperty);
        set => SetValue(ColourProperty, value);
    }

    /// <summary>
    /// Gets or sets the kind of thing, which gives the colour and the icon.
    /// </summary>
    public ItemKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>
    /// Gets or sets an icon (path data from <see cref="LineIcons"/>) to use instead of the kind's own; empty uses
    /// the kind's.
    /// </summary>
    public string Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets the state the corner dot shows.
    /// </summary>
    public ItemStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the corner dot may be shown.
    /// </summary>
    public bool ShowStatus
    {
        get => GetValue(ShowStatusProperty);
        set => SetValue(ShowStatusProperty, value);
    }

    /// <summary>
    /// Gives a status dot the style classes of a state.
    /// </summary>
    /// <param name="dot">
    /// The dot, with class <c>status-dot</c>.
    /// </param>
    /// <param name="status">
    /// The state to show.
    /// </param>
    internal static void SetDot(Ellipse dot, ItemStatus status)
    {
        dot.Classes.Set("on", status == ItemStatus.On);
        dot.Classes.Set("warning", status == ItemStatus.Warning);
        dot.Classes.Set("fault", status == ItemStatus.Fault);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.Applied += OnThemeApplied;
        ShowColour();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeManager.Instance.Applied -= OnThemeApplied;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty || change.Property == IconProperty || change.Property == ColourProperty)
        {
            string data = Icon.Length != 0 ? Icon : ItemKinds.Icon(Kind);
            _icon = data.Length != 0 ? LineIcons.Make(data) : null;
            _tile.Child = _icon;
            ShowColour();
        }
        else if (change.Property == StatusProperty || change.Property == ShowStatusProperty)
        {
            SetDot(_dot, Status);
            _dot.IsVisible = ShowStatus && Status != ItemStatus.None;
        }
    }

    private void OnThemeApplied(string themeId)
    {
        ShowColour();
    }

    private void ShowColour()
    {
        ItemColour colour = !ThemeManager.Instance.ColouredIcons ? ItemColour.None : Kind != ItemKind.None ? ItemKinds.Colour(Kind) : Colour;
        if (colour == ItemColour.None)
        {
            // Back to the styles: the text colour, or accent in the selected row.
            _tile.ClearValue(Border.BackgroundProperty);
            _icon?.ClearValue(Shape.StrokeProperty);
            return;
        }

        _tile[!Border.BackgroundProperty] = new DynamicResourceExtension(ThemeKeys.ItemTile(colour));
        if (_icon != null)
            _icon[!Shape.StrokeProperty] = new DynamicResourceExtension(ThemeKeys.Item(colour));
    }
}

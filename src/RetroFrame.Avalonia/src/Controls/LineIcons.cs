//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The one icon set of every Retro app: line drawings on a 16 by 16 grid, coloured by the theme.
/// </summary>
/// <remarks>
/// UI style guide section 11: one vector icon set, drawn as lines, 16 in size, never emoji or text characters.
/// Each icon is path data drawn with a 1.5 px stroke and no fill. <see cref="Make"/> builds a shape whose stroke
/// is the theme's text colour, or the colour a style sets (for example accent while chosen).
/// </remarks>
public static class LineIcons
{
    /// <summary>
    /// A painter's palette with three paint dots: the theme picker button.
    /// </summary>
    public const string Palette =
        "M8,2 C4.7,2 2,4.7 2,8 C2,11.3 4.7,14 8,14 C8.9,14 9.4,13.4 9.4,12.7 C9.4,12 9,11.7 9,11.1 "
        + "C9,10.5 9.5,10 10.1,10 L11.5,10 C12.9,10 14,8.9 14,7.5 C14,4.5 11.3,2 8,2 Z "
        + "M5,7.2 L5,7.3 M7.5,4.8 L7.5,4.9 M10.5,5.6 L10.5,5.7";

    /// <summary>
    /// A sun: the light mode.
    /// </summary>
    public const string Sun =
        "M5,8 A3,3 0 1 1 11,8 A3,3 0 1 1 5,8 Z M8,1 L8,2.5 M8,13.5 L8,15 M1,8 L2.5,8 M13.5,8 L15,8 "
        + "M3,3 L4.1,4.1 M11.9,11.9 L13,13 M3,13 L4.1,11.9 M11.9,4.1 L13,3";

    /// <summary>
    /// A crescent moon: the dark mode.
    /// </summary>
    public const string Moon = "M13.5,9.6 A5.8,5.8 0 1 1 6.4,2.5 A4.6,4.6 0 0 0 13.5,9.6 Z";

    /// <summary>
    /// A monitor on a stand: follow the operating system.
    /// </summary>
    public const string Monitor = "M2,3 L14,3 L14,11 L2,11 Z M5.5,14 L10.5,14 M8,11 L8,14";

    /// <summary>
    /// A check mark: the chosen item.
    /// </summary>
    public const string Check = "M3,8.5 L6.5,12 L13,4.5";

    /// <summary>
    /// A window with a panel on its left: show, narrow or hide the side panel.
    /// </summary>
    public const string SidePanel = "M2,3 L14,3 L14,13 L2,13 Z M6,3 L6,13";

    /// <summary>
    /// A gear: settings.
    /// </summary>
    public const string Gear =
        "M5.5,8 A2.5,2.5 0 1 1 10.5,8 A2.5,2.5 0 1 1 5.5,8 Z M8,1 L8,3 M8,13 L8,15 M1,8 L3,8 M13,8 L15,8 "
        + "M3.1,3.1 L4.5,4.5 M11.5,11.5 L12.9,12.9 M3.1,12.9 L4.5,11.5 M11.5,4.5 L12.9,3.1";

    /// <summary>
    /// Builds an icon shape: 16 by 16, 1.5 px line, no fill, class <c>line-icon</c> so styles can colour it.
    /// </summary>
    /// <param name="data">
    /// One of the path constants of this class.
    /// </param>
    /// <returns>
    /// The shape, ready to put in a button.
    /// </returns>
    public static Path Make(string data)
    {
        Path path = new Path
        {
            Data = Geometry.Parse(data),
            Width = 16,
            Height = 16,
            Stretch = Stretch.None,
            StrokeThickness = 1.5,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        path.Classes.Add("line-icon");
        return path;
    }
}

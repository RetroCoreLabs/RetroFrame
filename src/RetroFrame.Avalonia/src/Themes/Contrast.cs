//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Themes;

/// <summary>
/// Contrast between two colours, as the web accessibility guidelines (WCAG 2) define it.
/// </summary>
/// <remarks>
/// The UI style guide (section 9) asks for text at least 4.5:1 against its background. This is the calculation
/// the theme tests use to check every theme.
/// </remarks>
public static class Contrast
{
    /// <summary>
    /// The lowest contrast the style guide allows for text.
    /// </summary>
    public const double MinimumForText = 4.5;

    /// <summary>
    /// Works out the contrast ratio between two colours.
    /// </summary>
    /// <param name="a">
    /// One colour.
    /// </param>
    /// <param name="b">
    /// The other colour.
    /// </param>
    /// <returns>
    /// A ratio from 1 (no contrast) to 21 (black on white).
    /// </returns>
    public static double Ratio(Color a, Color b)
    {
        double la = Luminance(a);
        double lb = Luminance(b);
        double light = Math.Max(la, lb);
        double dark = Math.Min(la, lb);
        return (light + 0.05) / (dark + 0.05);
    }

    /// <summary>
    /// Picks black or white text for a background, whichever has the higher contrast.
    /// </summary>
    /// <param name="background">
    /// The background colour.
    /// </param>
    /// <returns>
    /// Black or white.
    /// </returns>
    public static Color TextOn(Color background)
    {
        return Ratio(background, Colors.Black) >= Ratio(background, Colors.White) ? Colors.Black : Colors.White;
    }

    // Relative luminance: each sRGB channel is turned back into light level, then weighted by how bright the eye
    // sees it (WCAG 2 definition).
    private static double Luminance(Color c)
    {
        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }

    private static double Channel(byte value)
    {
        double s = value / 255.0;
        return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }
}

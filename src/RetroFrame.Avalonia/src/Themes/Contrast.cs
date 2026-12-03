//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using Avalonia.Controls;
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

    /// <summary>
    /// Darkens a colour, keeping its hue, until white text on it reaches <see cref="MinimumForText"/>.
    /// </summary>
    /// <param name="colour">
    /// The colour, such as a theme's fault red.
    /// </param>
    /// <returns>
    /// The colour itself when white text already reads on it, else the first darker step where it does.
    /// </returns>
    public static Color DarkenForWhiteText(Color colour)
    {
        // Each step scales the three channels down by the same amount, so the hue stays and only the light changes.
        for (int step = 0; step <= 100; step++)
        {
            double scale = 1.0 - (step / 100.0);
            Color c = Color.FromArgb(colour.A, (byte)Math.Round(colour.R * scale), (byte)Math.Round(colour.G * scale), (byte)Math.Round(colour.B * scale));
            if (Ratio(c, Colors.White) >= MinimumForText)
                return c;
        }

        return Colors.Black;
    }

    /// <summary>
    /// Lists every place where a palette's text does not read: text below <see cref="MinimumForText"/> against what it
    /// stands on, and a danger fill that is not red. The theme test and the theme editor both use it.
    /// </summary>
    /// <param name="palette">
    /// The palette to check.
    /// </param>
    /// <returns>
    /// One plain line per problem, such as "Secondary text on Panel is 3.20"; empty when all is well.
    /// </returns>
    public static List<string> Problems(Palette palette)
    {
        List<string> low = new List<string>();
        ResourceDictionary rd = ThemeManager.BuildBrushDictionary(palette);
        string[] grounds = { ThemeKeys.Window, ThemeKeys.Panel, ThemeKeys.Raised };
        string[] texts = { ThemeKeys.Text, ThemeKeys.TextSecondary, ThemeKeys.TextMuted };
        for (int g = 0; g < grounds.Length; g++)
        {
            for (int t = 0; t < texts.Length; t++)
                Check(low, rd, texts[t], grounds[g]);
        }

        // Coloured text: the status lights on the bottom row, which is the panel colour. Accent, warning and fault are
        // otherwise fills and borders, which need no text contrast against the window.
        Check(low, rd, ThemeKeys.Accent, ThemeKeys.Panel);
        Check(low, rd, ThemeKeys.Warning, ThemeKeys.Panel);
        Check(low, rd, ThemeKeys.Fault, ThemeKeys.Panel);
        Check(low, rd, ThemeKeys.Text, ThemeKeys.Selected);
        Check(low, rd, ThemeKeys.Text, ThemeKeys.Hover);
        Check(low, rd, ThemeKeys.OnAccent, ThemeKeys.Accent);
        Check(low, rd, ThemeKeys.OnFault, ThemeKeys.Fault);

        // The danger button: white text that reads, on a fill that is still the theme's red (RetroTerm saw pale pink in
        // Dark).
        Check(low, rd, ThemeKeys.OnDanger, ThemeKeys.Danger);
        Color danger = ((ISolidColorBrush)rd[ThemeKeys.Danger]!).Color;
        if (danger.R <= danger.G || danger.R <= danger.B)
            low.Add("The danger fill is not red");
        Check(low, rd, ThemeKeys.FaultText, ThemeKeys.FaultBackground);
        Check(low, rd, ThemeKeys.Text, ThemeKeys.WarningBackground);
        return low;
    }

    private static void Check(List<string> low, ResourceDictionary rd, string text, string ground)
    {
        Color t = ((ISolidColorBrush)rd[text]!).Color;
        Color g = ((ISolidColorBrush)rd[ground]!).Color;
        double ratio = Ratio(t, g);
        if (ratio < MinimumForText)
            low.Add(Plain(text) + " on " + Plain(ground) + " is " + ratio.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
    }

    // "UiTextSecondaryBrush" reads as "TextSecondary".
    private static string Plain(string key)
    {
        string s = key.StartsWith("Ui", StringComparison.Ordinal) ? key.Substring(2) : key;
        return s.EndsWith("Brush", StringComparison.Ordinal) ? s.Substring(0, s.Length - 5) : s;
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

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;
using RetroFrame.Avalonia.Themes;

[assembly: AvaloniaTestApplication(typeof(RetroFrame.Avalonia.Tests.TestApp))]

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The application the headless tests run in: Fluent, then the real RetroFrame styles, as an app includes them.
/// </summary>
/// <remarks>
/// The real styles are loaded on purpose. A headless test without the theme draws controls with no template, and
/// then proves nothing (a trap the style guide's audit found).
/// </remarks>
public sealed class TestApp : Application
{
    /// <summary>
    /// Builds the application for the headless tests.
    /// </summary>
    /// <returns>
    /// The builder Avalonia.Headless.NUnit starts the tests with.
    /// </returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    /// <summary>
    /// Loads Fluent, the RetroFrame styles and every theme. Nothing is saved: the saver is null.
    /// </summary>
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude(new System.Uri("avares://RetroFrame.Avalonia.Tests/"))
        {
            Source = new System.Uri("avares://RetroFrame.Avalonia/Styles/RetroFrame.axaml"),
        });
        ThemeManager.Instance.Initialize(this, null, null);
    }
}

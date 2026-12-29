//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// What an app says about itself: its icon with the name and version beside it, one sentence on what it does, then
/// groups with a heading each, such as credits with links.
/// </summary>
/// <remarks>
/// Give it to <see cref="SettingsTab.AboutPage"/>. Text can be selected and copied, which helps in a fault report.
/// </remarks>
public sealed class AboutPage : UserControl
{
    private const double IconSize = 72;

    private readonly TextBlock _linkFailed;

    /// <summary>
    /// Initializes a new instance of the <see cref="AboutPage"/> class.
    /// </summary>
    /// <param name="appName">
    /// The name of the app.
    /// </param>
    /// <param name="version">
    /// The version, and when it was built if that is known, as it is to be read.
    /// </param>
    /// <param name="summary">
    /// One sentence on what the app does.
    /// </param>
    /// <param name="icon">
    /// The app's icon; null for none. It is drawn 72 wide, so give a larger one than the window's.
    /// </param>
    /// <param name="groups">
    /// The groups below, in the order shown.
    /// </param>
    public AboutPage(string appName, string version, string summary, IImage? icon, IReadOnlyList<AboutGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        OpenLink = OpenInBrowserAsync;

        SelectableTextBlock name = new SelectableTextBlock { Name = "AboutName", Text = appName, FontSize = 24, FontWeight = FontWeight.SemiBold };
        SelectableTextBlock versionText = Secondary(version);
        versionText.Name = "AboutVersion";
        SelectableTextBlock what = new SelectableTextBlock { Text = summary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        StackPanel beside = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        beside.Children.Add(name);
        beside.Children.Add(versionText);
        beside.Children.Add(what);

        Grid top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        if (icon != null)
        {
            Image picture = new Image { Name = "AboutIcon", Source = icon, Width = IconSize, Height = IconSize, Margin = new Thickness(0, 0, 20, 0), VerticalAlignment = VerticalAlignment.Top };
            RenderOptions.SetBitmapInterpolationMode(picture, global::Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
            AutomationProperties.SetName(picture, appName + " icon");
            top.Children.Add(picture);
        }

        Grid.SetColumn(beside, 1);
        top.Children.Add(beside);

        _linkFailed = new TextBlock { Name = "AboutLinkFailed", TextWrapping = TextWrapping.Wrap, IsVisible = false };
        _linkFailed.Classes.Add("warning-text");

        StackPanel all = new StackPanel { Spacing = 20 };
        all.Children.Add(top);
        all.Children.Add(_linkFailed);
        for (int i = 0; i < groups.Count; i++)
            all.Children.Add(Group(groups[i]));
        Content = all;
    }

    /// <summary>
    /// Opens a page in the web browser.
    /// </summary>
    /// <param name="link">
    /// The page.
    /// </param>
    /// <returns>
    /// False when no browser could be started.
    /// </returns>
    public delegate Task<bool> LinkOpener(Uri link);

    /// <summary>
    /// Gets or sets what opens a link. The system's web browser by default; a test puts its own here.
    /// </summary>
    public LinkOpener OpenLink { get; set; }

    private StackPanel Group(AboutGroup group)
    {
        // A thin line above the heading parts the groups.
        Border line = new Border { Height = 1 };
        line[!Border.BackgroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(ThemeKeys.Line);
        TextBlock heading = new TextBlock { Text = group.Title };
        heading.Classes.Add("section");
        StackPanel all = new StackPanel { Spacing = 12 };
        all.Children.Add(line);
        all.Children.Add(heading);
        for (int i = 0; i < group.Lines.Count; i++)
            all.Children.Add(Line(group.Lines[i]));
        return all;
    }

    private StackPanel Line(AboutLine line)
    {
        StackPanel all = new StackPanel { Spacing = 2 };
        all.Children.Add(new SelectableTextBlock { Text = line.Title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrEmpty(line.Text))
            all.Children.Add(Secondary(line.Text));
        if (line.Link is Uri link)
        {
            // The whole address is in the tip; the scheme says nothing to a reader.
            HyperlinkButton open = new HyperlinkButton { Content = (link.Host + link.PathAndQuery).TrimEnd('/'), HorizontalAlignment = HorizontalAlignment.Left };
            open.Classes.Add("link");
            ToolTip.SetTip(open, "Opens " + link.AbsoluteUri + " in the web browser");
            open.Click += async (_, _) => await FollowAsync(link);
            all.Children.Add(open);
        }

        return all;
    }

    private static SelectableTextBlock Secondary(string text)
    {
        // The "secondary" style is for TextBlock itself, so the colour is set here.
        SelectableTextBlock block = new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        block[!TextBlock.ForegroundProperty] = new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(ThemeKeys.TextSecondary);
        return block;
    }

    private async Task FollowAsync(Uri link)
    {
        bool opened = await OpenLink(link);
        _linkFailed.Text = opened ? null : "The web browser could not be started. The page is " + link.AbsoluteUri;
        _linkFailed.IsVisible = !opened;
    }

    private async Task<bool> OpenInBrowserAsync(Uri link)
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        return top != null && await top.Launcher.LaunchUriAsync(link);
    }
}

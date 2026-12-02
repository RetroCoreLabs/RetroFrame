//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.IO;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// Page tabs: one tab per page, a pinned first tab, closing shows the left neighbour, Ctrl+W closes.
/// </summary>
[TestFixture]
public class PageTabsTests
{
    /// <summary>
    /// Opening a page twice keeps one tab; the pinned tab cannot be closed; closing shows the tab to the left.
    /// </summary>
    [AvaloniaTest]
    public void MayClose_KeepsTheTab_AndPageMarginIsTheApps()
    {
        PageTabs tabs = new PageTabs { PageMargin = new global::Avalonia.Thickness(12) };
        tabs.Open("a", "A", new TextBlock());
        tabs.MayClose = key => key != "a";
        Assert.That(tabs.Close("a"), Is.False);
        Assert.That(tabs.Count, Is.EqualTo(1));
        tabs.MayClose = null;
        Assert.That(tabs.Close("a"), Is.True);
        Assert.That(tabs.PageMargin, Is.EqualTo(new global::Avalonia.Thickness(12)));
    }

    [AvaloniaTest]
    public void Tabs_OpenJumpCloseAndPinned()
    {
        PageTabs tabs = new PageTabs();
        Window window = new Window { Width = 700, Height = 300, Content = tabs };
        window.Show();
        try
        {
            tabs.Open("Overview", "Overview", new TextBlock { Text = "All modules" }, pinned: true);
            tabs.Open("TNFS", "TNFS Monitor", new TextBlock { Text = "TNFS" });
            tabs.Open("Users", "Users and Groups", new TextBlock { Text = "Users" });
            tabs.Open("TNFS", "TNFS Monitor", new TextBlock { Text = "a second copy" });
            Assert.That(tabs.Count, Is.EqualTo(3), "Opening an open page must not add a tab");
            Assert.That(tabs.SelectedKey, Is.EqualTo("TNFS"), "Opening an open page shows its tab");

            Assert.That(tabs.Close("Overview"), Is.False, "The pinned tab stays");
            string? closed = null;
            tabs.Closed += k => closed = k;
            Assert.That(tabs.Close("TNFS"), Is.True);
            Assert.That(closed, Is.EqualTo("TNFS"), "The app hears which tab closed");
            Assert.That(tabs.SelectedKey, Is.EqualTo("Overview"), "Closing the tab showing shows its left neighbour");

            tabs.Show("Users");
            Dispatcher.UIThread.RunJobs();
            WriteableBitmap? frame = window.CaptureRenderedFrame();
            Assert.That(frame, Is.Not.Null);
            string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "page-tabs");
            Directory.CreateDirectory(folder);
            frame!.Save(Path.Combine(folder, "tabs.png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);

            window.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.That(tabs.Count, Is.EqualTo(1), "Ctrl+W closes the tab showing");
            Assert.That(tabs.SelectedKey, Is.EqualTo("Overview"));
        }
        finally
        {
            window.Close();
        }
    }
}

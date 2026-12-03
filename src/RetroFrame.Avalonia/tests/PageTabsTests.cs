//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.IO;
using Avalonia;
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

    /// <summary>
    /// The close button is a 24 square with a round hover, "Close (Ctrl+W)"; it shows on the active tab and on a
    /// hovered one, and keeps its space when hidden so the tab does not change width.
    /// </summary>
    [AvaloniaTest]
    public void CloseButton_SquareRoundAndOnlyWhereItBelongs()
    {
        PageTabs tabs = new PageTabs();
        Window window = new Window { Width = 700, Height = 300, Content = tabs };
        window.Show();
        try
        {
            tabs.Open("TNFS", "TNFS Monitor", new TextBlock());
            tabs.Open("Users", "Users and Groups", new TextBlock());
            Dispatcher.UIThread.RunJobs();
            TabCloseButton active = Find<TabCloseButton>(window, "TabClose_Users");
            TabCloseButton other = Find<TabCloseButton>(window, "TabClose_TNFS");
            Assert.That(active.Bounds.Width, Is.EqualTo(24));
            Assert.That(active.Bounds.Height, Is.EqualTo(24));
            Assert.That(active.CornerRadius.TopLeft, Is.EqualTo(12), "Round");
            Assert.That(ToolTip.GetTip(active), Is.EqualTo("Close (Ctrl+W)"));
            Assert.That(active.Opacity, Is.EqualTo(1), "Shown on the active tab");
            Assert.That(other.Opacity, Is.EqualTo(0), "Hidden on another tab");
            Assert.That(other.IsHitTestVisible, Is.False, "And not clickable");
            Assert.That(other.Bounds.Width, Is.EqualTo(24), "Its space is kept");

            Control otherTab = Find<Control>(window, "Tab_TNFS");
            double width = otherTab.Bounds.Width;
            global::Avalonia.Point middle = otherTab.TranslatePoint(new global::Avalonia.Point(otherTab.Bounds.Width / 2, otherTab.Bounds.Height / 2), window)!.Value;
            window.MouseMove(middle);
            Dispatcher.UIThread.RunJobs();
            Assert.That(other.Opacity, Is.EqualTo(1), "Shown while its tab is hovered");
            Assert.That(otherTab.Bounds.Width, Is.EqualTo(width), "The tab keeps its width");
            Save(window, "tabs-close");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The pop-out button: an icon only, 24 square, its icon and tooltip turn when the thing is in its own window.
    /// </summary>
    [AvaloniaTest]
    public void PopOutButton_IconAndTips()
    {
        PopOutButton button = new PopOutButton();
        Window window = new Window { Width = 200, Height = 100, Content = button };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.That(button.Bounds.Width, Is.EqualTo(24));
            Assert.That(button.Bounds.Height, Is.EqualTo(24));
            Assert.That(button.Content, Is.InstanceOf<global::Avalonia.Controls.Shapes.Path>(), "An icon, no text");
            Assert.That(ToolTip.GetTip(button), Is.EqualTo("Open in own window"));
            Assert.That(button.IconData, Is.EqualTo(LineIcons.PopOut));
            object before = button.Content!;
            button.IsInOwnWindow = true;
            Assert.That(ToolTip.GetTip(button), Is.EqualTo("Back to main window"));
            Assert.That(button.IconData, Is.EqualTo(LineIcons.PutBack), "The arrow turns");
            Assert.That(button.Content, Is.Not.SameAs(before), "The icon drawn is the new one");
            Save(window, "pop-out-back");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The icon toggle: 24 square, icon only, its tooltip; while on it has the selected fill and an accent icon.
    /// </summary>
    [AvaloniaTest]
    public void IconToggleButton_PressedWhileOn()
    {
        RetroFrame.Avalonia.Themes.ThemeManager.Instance.Apply("Light", persist: false);
        IconToggleButton button = new IconToggleButton { Icon = LineIcons.Keyboard, Tip = "Virtual keyboard" };
        Window window = new Window { Width = 200, Height = 100, Content = button };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.That(button.Bounds.Width, Is.EqualTo(24));
            Assert.That(button.Bounds.Height, Is.EqualTo(24));
            Assert.That(ToolTip.GetTip(button), Is.EqualTo("Virtual keyboard"));
            global::Avalonia.Controls.Shapes.Path icon = (global::Avalonia.Controls.Shapes.Path)button.Content!;
            global::Avalonia.Media.IBrush? off = icon.Stroke;
            button.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(icon.Stroke, Is.Not.EqualTo(off), "The icon turns accent while on");
            Assert.That(((global::Avalonia.Media.ISolidColorBrush)icon.Stroke!).Color, Is.EqualTo(((global::Avalonia.Media.ISolidColorBrush)Accent(button)).Color));
            Save(window, "icon-toggle-on");
        }
        finally
        {
            window.Close();
        }
    }

    private static object Accent(Control control)
    {
        Assert.That(control.TryFindResource("UiAccentBrush", control.ActualThemeVariant, out object? brush), Is.True);
        return brush!;
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }

    private static T Find<T>(global::Avalonia.Visual under, string name)
        where T : Control
    {
        System.Collections.Generic.List<global::Avalonia.Visual> all = new System.Collections.Generic.List<global::Avalonia.Visual>(global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(under));
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is T c && c.Name == name)
                return c;
        }

        throw new AssertionException("No " + typeof(T).Name + " named " + name);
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

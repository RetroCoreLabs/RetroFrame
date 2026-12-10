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
    /// The all-tabs button shows by default; an app with its own list turns it off and it stays off.
    /// </summary>
    [AvaloniaTest]
    public void TabListButton_ShownByDefault_AndCanBeTurnedOff()
    {
        PageTabs tabs = new PageTabs();
        Window window = new Window { Width = 700, Height = 300, Content = tabs };
        window.Show();
        try
        {
            tabs.Open("a", "A", new TextBlock());
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<Button>(window, "TabList").IsVisible, Is.True, "Shown by default");
            tabs.ShowTabListButton = false;
            tabs.Open("b", "B", new TextBlock());
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<Button>(window, "TabList").IsVisible, Is.False, "Turned off, and still off after another tab");
        }
        finally
        {
            window.Close();
        }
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

    /// <summary>
    /// The Tab style in Settings, Appearance changes every strip that follows it, at once, and is saved with the theme
    /// choice; no strip can keep a look of its own.
    /// </summary>
    [AvaloniaTest]
    public void TabStyleSetting_FollowedAndSaved()
    {
        RetroFrame.Avalonia.Themes.ThemeManager themes = RetroFrame.Avalonia.Themes.ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        themes.SetTabLook(TabLook.TwoLines, persist: false);
        PageTabs follows = new PageTabs();
        SettingsTab settings = new SettingsTab();
        StackPanel both = new StackPanel();
        both.Children.Add(follows);
        both.Children.Add(settings);
        Window window = new Window { Width = 900, Height = 700, Content = both };
        window.Show();
        try
        {
            follows.Open("a", "Session", new TextBlock());
            follows.SetDetail("a", "Connected");
            Dispatcher.UIThread.RunJobs();
            Assert.That(follows.Look, Is.EqualTo(TabLook.TwoLines));

            Find<Button>(window, "TabLookCard").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.That(themes.TabLook, Is.EqualTo(TabLook.Card));
            Assert.That(follows.Look, Is.EqualTo(TabLook.Card), "The strip follows the setting at once");
            Assert.That(Find<TextBlock>(window, "TabDetail_a").IsVisible, Is.False, "Card: no detail line");
            Assert.That(themes.SavedChoice, Does.Contain("CardTabs"), "Saved with the theme choice");
            Assert.That(Find<Button>(window, "TabLookCard").Classes.Contains("chosen"), Is.True, "The card choice shows as chosen");
            Window alone = new Window { Width = 420, Height = 160, Content = new TabLookChoices { Margin = new Thickness(12) } };
            alone.Show();
            Save(alone, "tab-style-choices", themes, "Dark");
            Save(alone, "tab-style-choices-light", themes, "Light");
            alone.Close();

            // An app that runs its own command (ui.tabs.style) gets the click instead.
            TabLook? asked = null;
            settings.TabLookChoices.PickTabLook = look => asked = look;
            Find<Button>(window, "TabLookTwoLines").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(asked, Is.EqualTo(TabLook.TwoLines));
            Assert.That(themes.TabLook, Is.EqualTo(TabLook.Card), "The app decides");

            // A line saved before the tab style existed reads as two lines; a line with it reads back as card.
            themes.Initialize(Application.Current!, "Light;Light;RetroDark", null);
            Assert.That(themes.TabLook, Is.EqualTo(TabLook.TwoLines), "An older line means two lines");
            themes.Initialize(Application.Current!, "Light;Light;RetroDark;CardTabs;Folded=Retro", null);
            Assert.That(themes.TabLook, Is.EqualTo(TabLook.Card));
            Assert.That(themes.IsGroupFolded(RetroFrame.Avalonia.Themes.ThemeGroups.Retro), Is.True);
        }
        finally
        {
            themes.SetTabLook(TabLook.TwoLines, persist: false);
            window.Close();
        }
    }

    /// <summary>
    /// A tab the user cannot close (RetroSchematic's pages of the open card): no close button, Ctrl+W and a middle
    /// click leave it, but the app removes it with Close.
    /// </summary>
    [AvaloniaTest]
    public void UserCannotClose_AppCanRemove()
    {
        PageTabs tabs = new PageTabs();
        Window window = new Window { Width = 900, Height = 300, Content = tabs };
        window.Show();
        try
        {
            tabs.Open("p1", "Page 1", new TextBlock(), userCanClose: false);
            tabs.Open("free", "Settings", new TextBlock());
            Dispatcher.UIThread.RunJobs();
            Assert.That(Has(window, "TabClose_p1"), Is.False, "No close button");
            Assert.That(Has(window, "TabClose_free"), Is.True, "An ordinary tab keeps its close button");
            tabs.Show("p1");
            Assert.That(tabs.CloseByUser("p1"), Is.False, "Ctrl+W and a middle click leave it");
            Assert.That(tabs.Count, Is.EqualTo(2));
            Assert.That(tabs.Close("p1"), Is.True, "The app removes it");
            Assert.That(tabs.Count, Is.EqualTo(1));
            Assert.That(tabs.CloseByUser("free"), Is.True, "An ordinary tab closes the user's way");
        }
        finally
        {
            window.Close();
        }
    }

    private static bool Has(Window window, string name)
    {
        foreach (global::Avalonia.Visual v in global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(window))
        {
            if (v is Control c && c.Name == name)
                return true;
        }

        return false;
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

    /// <summary>
    /// The standard strip: scroll buttons only while the tabs do not fit, a status dot, the new-tab button only with a
    /// handler, the app's own buttons at the end, moving a tab, taking one out; drawn in the light and dark themes.
    /// </summary>
    [AvaloniaTest]
    public void Strip_OverflowDotNewToolsMovePopOut()
    {
        RetroFrame.Avalonia.Themes.ThemeManager themes = RetroFrame.Avalonia.Themes.ThemeManager.Instance;
        themes.Initialize(Application.Current!, null, null);
        PageTabs tabs = new PageTabs();
        Window window = new Window { Width = 900, Height = 200, Content = tabs };
        window.Show();
        try
        {
            tabs.Open("Overview", "Overview", new TextBlock(), pinned: true);
            tabs.Open("a", "localhost:9010", new TextBlock());
            tabs.Open("b", "ND-100 console", new TextBlock());
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<Button>(window, "TabScrollBack").IsVisible, Is.False, "No scroll buttons while the tabs fit");
            Assert.That(Find<Button>(window, "TabNew").IsVisible, Is.False, "No new-tab button without a handler");

            int asked = 0;
            tabs.NewTabRequested += () => asked++;
            Find<Button>(window, "TabNew").RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(asked, Is.EqualTo(1));
            tabs.Tools = new Button { Content = "Menu", Name = "AppMenu" };
            tabs.SetStatus("a", ItemStatus.On);
            tabs.SetStatus("b", ItemStatus.Fault);
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<global::Avalonia.Controls.Shapes.Ellipse>(window, "TabDot_a").IsVisible, Is.True);
            Assert.That(Find<Button>(window, "AppMenu").IsVisible, Is.True);

            tabs.Move("b", 0);
            Assert.That(string.Join(",", tabs.Keys), Is.EqualTo("Overview,b,a"), "The pinned tab stays first");
            string? out1 = null;
            tabs.PopOutRequested += k => out1 = k;
            Assert.That(tabs.RequestPopOut("a"), Is.True);
            Assert.That(out1, Is.EqualTo("a"));
            Assert.That(tabs.RequestPopOut("Overview"), Is.False, "A pinned tab stays");

            tabs.SetTitle("a", "ND-100 (connected)");
            Assert.That(Find<TextBlock>(window, "TabDetail_a").IsVisible, Is.False, "No second line until asked");
            tabs.SetDetail("a", "Connected, 9600 baud");
            tabs.SetIcon("b", LineIcons.Make(LineIcons.Plus));
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<TextBlock>(window, "TabDetail_a").Text, Is.EqualTo("Connected, 9600 baud"));
            Assert.That(Find<TextBlock>(window, "TabDetail_a").IsVisible, Is.True);
            Assert.That(ToolTip.GetTip(Find<Button>(window, "TabTitle_a")), Is.EqualTo("ND-100 (connected)"), "SetTitle changes the tooltip");
            Assert.That(Find<ContentControl>(window, "TabIcon_b").IsVisible, Is.True);
            tabs.TabMenuOpening += (k, items) => items.Add(new MenuItem { Header = "Pop out " + k });
            Find<Control>(window, "Tab_a").RaiseEvent(new ContextRequestedEventArgs());
            Assert.That(tabs.LastMenu != null && tabs.LastMenu.IsOpen, Is.True, "Right click opens the app's menu");
            Assert.That(((MenuItem)tabs.LastMenu!.Items[0]!).Header, Is.EqualTo("Pop out a"));
            tabs.LastMenu.Close();

            tabs.Show("a");
            Save(window, "strip-light", themes, "Light");
            Save(window, "strip-dark", themes, "Dark");
            RetroFrame.Avalonia.Themes.ThemeManager.Instance.SetTabLook(TabLook.Card, persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<TextBlock>(window, "TabDetail_a").IsVisible, Is.False, "Card tabs have no detail line");
            Assert.That(Find<ContentControl>(window, "TabIcon_b").Classes.Contains("tab-icon-box"), Is.False, "Card icons are not boxed");
            Save(window, "strip-card", themes, "Dark");
            RetroFrame.Avalonia.Themes.ThemeManager.Instance.SetTabLook(TabLook.TwoLines, persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<TextBlock>(window, "TabDetail_a").IsVisible, Is.True, "Back to two lines");
            Assert.That(Find<ContentControl>(window, "TabIcon_b").Classes.Contains("tab-icon-box"), Is.True);

            for (int i = 0; i < 12; i++)
                tabs.Open("more" + i, "Session " + i, new TextBlock());
            Dispatcher.UIThread.RunJobs();
            Assert.That(Find<Button>(window, "TabScrollBack").IsVisible, Is.True, "Scroll buttons when the tabs do not fit");
            Assert.That(Find<Button>(window, "TabScrollOn").IsVisible, Is.True);
            Control last = Find<Control>(window, "Tab_more11");
            Point corner = last.TranslatePoint(new Point(last.Bounds.Width, 0), Find<ScrollViewer>(window, "TabScroll"))!.Value;
            Assert.That(corner.X, Is.LessThanOrEqualTo(Find<ScrollViewer>(window, "TabScroll").Viewport.Width + 1), "The chosen tab is scrolled into view");
            Save(window, "strip-overflow", themes, "Dark");

            // Widening tabs after Open (icons and detail lines) keeps the chosen tab in view.
            for (int i = 0; i < 12; i++)
            {
                tabs.SetIcon("more" + i, LineIcons.Make(LineIcons.Plus));
                tabs.SetDetail("more" + i, "Connected, 9600 baud, a long line");
            }

            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Point wide = last.TranslatePoint(new Point(last.Bounds.Width, 0), Find<ScrollViewer>(window, "TabScroll"))!.Value;
            Assert.That(wide.X, Is.LessThanOrEqualTo(Find<ScrollViewer>(window, "TabScroll").Viewport.Width + 1), "Still in view after the tabs grew");
        }
        finally
        {
            window.Close();
            themes.Apply("Light", persist: false);
        }
    }

    private static void Save(Window window, string name, RetroFrame.Avalonia.Themes.ThemeManager themes, string theme)
    {
        themes.Apply(theme, persist: false);
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "page-tabs");
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }
}

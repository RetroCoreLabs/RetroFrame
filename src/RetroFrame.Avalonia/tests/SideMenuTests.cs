//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// The ready-made side menu (UI style guide sections 3 and 14): filter, grouping, indent, description and the strip.
/// </summary>
[TestFixture]
public class SideMenuTests
{
    /// <summary>
    /// The filter shows the rows that match and the groups they are in, says when nothing matches, and gives a row back
    /// the visibility the app chose. Esc empties it.
    /// </summary>
    [AvaloniaTest]
    public void Filter_ShowsMatchesAndTheirGroups()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            menu.FilterText = "bbc";
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "BBC Micro").IsEffectivelyVisible, Is.True, "Upper and lower case are the same");
            Assert.That(Row(menu, "Apple II").IsEffectivelyVisible, Is.False);
            Assert.That(Group(menu, "Acorn").IsEffectivelyVisible, Is.True);
            Assert.That(Group(menu, "Apple").IsEffectivelyVisible, Is.False, "A subgroup with no match");
            Assert.That(Group(menu, "All machines").IsEffectivelyVisible, Is.True, "Its subgroup has a match");
            Assert.That(Group(menu, "Favourites").IsEffectivelyVisible, Is.False, "A section with no match");
            Assert.That(Named<TextBlock>(menu, "SideMenuNothing").IsEffectivelyVisible, Is.False);

            menu.FilterText = "zzz";
            Dispatcher.UIThread.RunJobs();
            Assert.That(Named<TextBlock>(menu, "SideMenuNothing").IsEffectivelyVisible, Is.True);

            Named<TextBox>(menu, "SideMenuFilter").Focus();
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(menu.FilterText, Is.Empty);
            Assert.That(Row(menu, "Apple II").IsEffectivelyVisible, Is.True);
            Assert.That(Row(menu, "Switched off").IsEffectivelyVisible, Is.False, "The app hid this one");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The strip shows every row and none of the other parts, even with a filter; open again the filter is back.
    /// </summary>
    [AvaloniaTest]
    public void Strip_ShowsEveryRow()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            menu.FilterText = "bbc";
            frame.SidePanelState = SidePanelState.Narrow;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "Apple II").IsEffectivelyVisible, Is.True);
            Assert.That(Named<TextBox>(menu, "SideMenuFilter").IsEffectivelyVisible, Is.False);
            Assert.That(Named<ComboBox>(menu, "SideMenuGrouping").IsEffectivelyVisible, Is.False);
            Assert.That(Named<Border>(menu, "SideMenuDescription").IsEffectivelyVisible, Is.False);
            ItemTile tile = Row(menu, "BBC Micro").FindDescendantOfType<ItemTile>()!;
            Assert.That(tile.TranslatePoint(new Point(12, 0), window)!.Value.X, Is.EqualTo(AppFrame.NarrowWidth / 2).Within(1.0), "An indented icon is in the middle too");
            List<Visual> inStrip = new List<Visual>(Group(menu, "Acorn").GetVisualDescendants());
            for (int i = 0; i < inStrip.Count; i++)
                Assert.That(inStrip[i].IsEffectivelyVisible, Is.False, "A subgroup has no line in the strip");
            Save(window, "side-menu-strip");

            frame.SidePanelState = SidePanelState.Open;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "Apple II").IsEffectivelyVisible, Is.False, "The filter is back");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Entries are indented, the description stays at the bottom while the rows scroll, and new rows for another
    /// grouping get the selected mark.
    /// </summary>
    [AvaloniaTest]
    public void Layout_IndentDescriptionAndGrouping()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            double plain = Row(menu, "Amiga").FindDescendantOfType<ItemTile>()!.TranslatePoint(default, window)!.Value.X;
            double moved = Row(menu, "BBC Micro").FindDescendantOfType<ItemTile>()!.TranslatePoint(default, window)!.Value.X;
            Assert.That(moved - plain, Is.EqualTo(SideNavItem.IndentStep));
            Border description = Named<Border>(menu, "SideMenuDescription");
            Border side = Named<Border>(window, "SidePanelHost");
            double bottom = description.TranslatePoint(new Point(0, description.Bounds.Height), side)!.Value.Y;
            Assert.That(bottom, Is.EqualTo(side.Bounds.Height - 8).Within(1.0), "At the bottom of the panel, inside its padding");
            ScrollViewer scroll = Named<ScrollViewer>(menu, "SideMenuScroll");
            Assert.That(scroll.Extent.Height, Is.GreaterThan(scroll.Viewport.Height), "The rows scroll by themselves");
            Save(window, "side-menu-RetroDark");
            ThemeManager.Instance.Apply("Light", persist: false);
            Save(window, "side-menu-Light");

            frame.SelectedNavKey = "bbc";
            ComboBox grouping = Named<ComboBox>(menu, "SideMenuGrouping");
            grouping.SelectedItem = "Alphabetical";
            Assert.That(menu.Grouping, Is.EqualTo("Alphabetical"));
            menu.Rows = new SideNavItem { Text = "BBC Micro", Key = "bbc" };
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "BBC Micro").IsSelected, Is.True);
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    private static (Window Window, AppFrame Frame, SideMenu Menu) Open()
    {
        StackPanel rows = new StackPanel();
        rows.Children.Add(new SideNavGroup { Text = "Favourites", Picture = "⭐" });
        rows.Children.Add(new SideNavItem { Text = "Amiga", Kind = ItemKind.Mount });
        rows.Children.Add(new SideNavGroup { Text = "All machines" });
        rows.Children.Add(new SideNavGroup { Text = "Acorn", IsSubgroup = true });
        rows.Children.Add(new SideNavItem { Text = "BBC Micro", Key = "bbc", Kind = ItemKind.Econet, Indent = 1, Status = ItemStatus.On });
        rows.Children.Add(new SideNavGroup { Text = "Apple", IsSubgroup = true });
        rows.Children.Add(new SideNavItem { Text = "Apple II", Kind = ItemKind.Drive, Indent = 1 });
        rows.Children.Add(new SideNavItem { Text = "Switched off", IsVisible = false });
        for (int i = 0; i < 20; i++)
            rows.Children.Add(new SideNavItem { Text = "Machine " + i, Kind = ItemKind.Server, Indent = 1 });
        SideMenu menu = new SideMenu
        {
            ShowFilter = true,
            FilterHint = "Filter machines",
            Groupings = new[] { "CPU", "Brand", "Alphabetical" },
            Grouping = "Brand",
            Rows = rows,
            Description = new TextBlock { Text = "BBC Micro\n6502A, 2 MHz, 32 KB\nAcorn, 1981", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
        };
        AppFrame frame = new AppFrame { AppName = "RetroTest", SidePanel = menu };
        Window window = new Window { Width = 800, Height = 600, Content = frame };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, frame, menu);
    }

    private static SideNavItem Row(Visual under, string text)
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is SideNavItem item && item.Text == text)
                return item;
        }

        throw new AssertionException("No row " + text);
    }

    private static SideNavGroup Group(Visual under, string text)
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is SideNavGroup group && group.Text == text)
                return group;
        }

        throw new AssertionException("No group " + text);
    }

    private static T Named<T>(Visual under, string name)
        where T : Control
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is T c && c.Name == name)
                return c;
        }

        throw new AssertionException("No " + typeof(T).Name + " named " + name);
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }
}

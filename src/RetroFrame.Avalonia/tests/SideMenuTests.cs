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
using Avalonia.Controls.Primitives;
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

    /// <summary>
    /// A section that can fold hides its rows and subgroups on a click, in the strip too, and shows them again; the
    /// filter looks inside folded sections. A section that cannot fold takes no click.
    /// </summary>
    [AvaloniaTest]
    public void Fold_HidesTheRowsUnderASection()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            SideNavGroup all = Group(menu, "All machines");
            Button head = Named<Button>(all, "GroupHead");
            Assert.That(head.IsHitTestVisible, Is.False, "Cannot fold unless the app says so");
            all.CanFold = true;
            Dispatcher.UIThread.RunJobs();
            head.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.That(all.IsExpanded, Is.False);
            Assert.That(Row(menu, "BBC Micro").IsEffectivelyVisible, Is.False);
            Assert.That(Group(menu, "Acorn").IsEffectivelyVisible, Is.False, "Its subgroups fold too");
            Assert.That(Row(menu, "Amiga").IsEffectivelyVisible, Is.True, "Another section stays");
            Save(window, "side-menu-folded");

            menu.FilterText = "bbc";
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "BBC Micro").IsEffectivelyVisible, Is.True, "The filter looks inside");
            menu.FilterText = string.Empty;
            frame.SidePanelState = SidePanelState.Narrow;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "BBC Micro").IsEffectivelyVisible, Is.False, "Folded in the strip too");
            Assert.That(all.IsEffectivelyVisible, Is.False, "A folded section draws no line in the strip");
            Assert.That(Group(menu, "Favourites").IsEffectivelyVisible, Is.True, "A section with rows keeps its line");
            frame.SidePanelState = SidePanelState.Open;
            Dispatcher.UIThread.RunJobs();
            Assert.That(all.IsEffectivelyVisible, Is.True, "Open, the heading stays so it can be opened again");
            all.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "BBC Micro").IsEffectivelyVisible, Is.True);
            Assert.That(Row(menu, "Switched off").IsEffectivelyVisible, Is.False, "The app's own choice is kept");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Double click and Enter start a row's thing; a single click is still a click. The note shows open, not in the
    /// strip. The right-click menu opens from the keyboard.
    /// </summary>
    [AvaloniaTest]
    public void Row_StartNoteAndMenu()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            SideNavItem row = Row(menu, "BBC Micro");
            Counter started = new Counter();
            Counter clicked = new Counter();
            row.StartCommand = started;
            row.Command = clicked;
            row.CommandParameter = "bbc";
            row.Note = "NDFS";
            row.ContextMenu = new ContextMenu();
            row.ContextMenu.Items.Add(new MenuItem { Header = "Rename" });
            Dispatcher.UIThread.RunJobs();

            Point middle = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
            // The two clicks of a double click are sent back to back, with nothing run between them: Avalonia counts a
            // double click by the real time between the clicks, and GitHub's slower machine once let them drift apart
            // into two single clicks (2026-12-04). The clicks are still clicks; only the second one starts.
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.That(started.Times, Is.EqualTo(1), "The second click of a double click starts");
            Assert.That(started.Parameter, Is.EqualTo("bbc"));
            Assert.That(clicked.Times, Is.GreaterThanOrEqualTo(1), "A click is still a click");

            // A further click is never a start: on a fast machine it is the third click, on a slow one a single click.
            int clicks = clicked.Times;
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.That(started.Times, Is.EqualTo(1), "One more click does not start");
            Assert.That(clicked.Times, Is.EqualTo(clicks + 1), "One click is a click");

            row.Focus();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(started.Times, Is.EqualTo(2), "Enter starts");

            TextBlock note = WithClass(row, "nav-note");
            Assert.That(note.Text, Is.EqualTo("NDFS"));
            Assert.That(note.IsEffectivelyVisible, Is.True);

            row.Focus();
            window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.That(row.ContextMenu.IsOpen, Is.True, "Shift+F10 opens the row's menu");
            row.ContextMenu.Close();

            frame.SidePanelState = SidePanelState.Narrow;
            Dispatcher.UIThread.RunJobs();
            Assert.That(note.IsEffectivelyVisible, Is.False, "No note in the strip");

            // "Start another" only where the app allows several: off by default, first in the app's own menu when on,
            // and its own small menu when the app has none.
            Assert.That(Entry(row.ContextMenu!, "StartAnother"), Is.Null, "Off by default");
            Counter another = new Counter();
            row.StartAnotherCommand = another;
            MenuItem? entry = Entry(row.ContextMenu!, "StartAnother");
            Assert.That(entry, Is.Not.Null);
            Assert.That(row.ContextMenu!.Items.IndexOf(entry), Is.EqualTo(0), "First in the app's menu");
            entry!.Command!.Execute(entry.CommandParameter);
            Assert.That(another.Times, Is.EqualTo(1));
            Assert.That(another.Parameter, Is.EqualTo("bbc"));
            row.StartAnotherParameter = "another bbc";
            entry.Command!.Execute(entry.CommandParameter);
            Assert.That(another.Parameter, Is.EqualTo("another bbc"), "Its own parameter, not the row's");
            row.StartAnotherText = "Connect";
            Assert.That(entry.Header, Is.EqualTo("Connect"), "Named per app");
            row.EditSettingsCommand = another;
            MenuItem? settings = Entry(row.ContextMenu!, "EditSettings");
            Assert.That(settings!.Header, Is.EqualTo("Edit settings..."));
            Assert.That(row.ContextMenu!.Items.IndexOf(settings), Is.EqualTo(1), "After the start entry");
            row.EditSettingsCommand = null;
            Assert.That(Entry(row.ContextMenu!, "EditSettings"), Is.Null);
            row.StartAnotherCommand = null;
            Assert.That(Entry(row.ContextMenu!, "StartAnother"), Is.Null, "Off again");
            Assert.That(row.ContextMenu!.Items.Count, Is.EqualTo(1), "The app's own entries stay");
            SideNavItem plain = Row(menu, "Apple II");
            plain.StartAnotherCommand = another;
            Assert.That(Entry(plain.ContextMenu!, "StartAnother"), Is.Not.Null, "A menu is made for it");
            plain.StartAnotherCommand = null;
            Assert.That(plain.ContextMenu, Is.Null, "And taken away again");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// A side menu inside the app's own control learns about the strip too, and the frame does not scroll around it;
    /// also when the app puts the menu in after the frame is on screen.
    /// </summary>
    [AvaloniaTest]
    public void MenuInsideAppControl_FollowsTheStrip()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            frame.SidePanel = null;
            UserControl own = new UserControl();
            frame.SidePanel = own;
            Dispatcher.UIThread.RunJobs();
            own.Content = new Border { Child = menu };
            Dispatcher.UIThread.RunJobs();
            menu.FilterText = "bbc";
            frame.SidePanelState = SidePanelState.Narrow;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Row(menu, "Apple II").IsEffectivelyVisible, Is.True, "The strip shows every row");
            Assert.That(Named<TextBox>(menu, "SideMenuFilter").IsEffectivelyVisible, Is.False);
            frame.SidePanelState = SidePanelState.Open;
            Dispatcher.UIThread.RunJobs();
            ScrollViewer outer = Named<Border>(window, "SidePanelHost").FindDescendantOfType<ScrollViewer>()!;
            Assert.That(outer.VerticalScrollBarVisibility, Is.EqualTo(global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled), "Only the menu scrolls");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The description with a title line (section 3): the arrow folds the details to the title line and opens them
    /// again, the title and the app's button stay, and each click tells the app the new state to save.
    /// </summary>
    [AvaloniaTest]
    public void Description_FoldsToTheTitleLineAndOpens()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            Button start = new Button { Name = "Start", Content = "Start" };
            menu.DescriptionTitle = "BBC Micro";
            menu.DescriptionActions = start;
            List<bool> told = new List<bool>();
            menu.DescriptionLayoutChanged += (folded, height) => told.Add(folded);
            Dispatcher.UIThread.RunJobs();

            ScrollViewer details = Named<ScrollViewer>(menu, "SideMenuDescriptionDetails");
            Button fold = Named<Button>(menu, "SideMenuDescriptionFold");
            Assert.That(details.IsEffectivelyVisible, Is.True, "Open at first");
            Assert.That(FindText(details, "6502A"), Is.True, "The details show the app's text");
            Assert.That(global::Avalonia.Automation.AutomationProperties.GetName(fold), Is.EqualTo("Fold the description to one line"));
            Save(window, "side-menu-description-open-RetroDark");
            ThemeManager.Instance.Apply("Light", persist: false);
            Save(window, "side-menu-description-open-Light");

            fold.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.That(menu.IsDescriptionFolded, Is.True);
            Assert.That(details.IsEffectivelyVisible, Is.False, "Folded: the details are hidden");
            Assert.That(Named<ContentControl>(menu, "SideMenuDescriptionTitle").IsEffectivelyVisible, Is.True, "The title line stays");
            Assert.That(start.IsEffectivelyVisible, Is.True, "The app's button stays");
            Assert.That(Named<Thumb>(menu, "SideMenuDescriptionEdge").IsEffectivelyVisible, Is.False, "Nothing to drag while folded");
            Assert.That(global::Avalonia.Automation.AutomationProperties.GetName(fold), Is.EqualTo("Show the description"));
            Save(window, "side-menu-description-folded-Light");
            ThemeManager.Instance.Apply("RetroDark", persist: false);
            Save(window, "side-menu-description-folded-RetroDark");

            fold.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.That(details.IsEffectivelyVisible, Is.True, "Open again");
            Assert.That(told, Is.EqualTo(new[] { true, false }), "Each click tells the app");
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// Dragging the upper edge up makes the details higher, never past two fifths of the menu nor under the lowest
    /// height; the end of the drag tells the app the height.
    /// </summary>
    [AvaloniaTest]
    public void Description_EdgeDragChangesTheHeight()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            menu.DescriptionTitle = "BBC Micro";
            Dispatcher.UIThread.RunJobs();
            ScrollViewer details = Named<ScrollViewer>(menu, "SideMenuDescriptionDetails");
            Thumb edge = Named<Thumb>(menu, "SideMenuDescriptionEdge");
            double first = details.Bounds.Height;
            double saved = double.NaN;
            menu.DescriptionLayoutChanged += (folded, height) => saved = height;

            Drag(edge, -30);
            Dispatcher.UIThread.RunJobs();
            Assert.That(details.Bounds.Height, Is.EqualTo(first + 30).Within(0.5), "Up makes it higher");
            Assert.That(menu.DescriptionHeight, Is.EqualTo(first + 30).Within(0.5));
            Assert.That(saved, Is.EqualTo(first + 30).Within(0.5), "The end of the drag tells the app");

            Drag(edge, -10000);
            Dispatcher.UIThread.RunJobs();
            Assert.That(menu.DescriptionHeight, Is.EqualTo(menu.Bounds.Height * 0.4).Within(0.5), "No higher than two fifths");

            Drag(edge, 10000);
            Dispatcher.UIThread.RunJobs();
            Assert.That(menu.DescriptionHeight, Is.EqualTo(SideMenu.MinDescriptionHeight), "No lower than the lowest");
            Assert.That(details.Bounds.Height, Is.EqualTo(SideMenu.MinDescriptionHeight).Within(0.5));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// The state the app saved is shown when it gives it back at start: folded, and the dragged height.
    /// </summary>
    [AvaloniaTest]
    public void Description_ShowsTheSavedState()
    {
        (Window window, AppFrame frame, SideMenu menu) = Open();
        try
        {
            menu.DescriptionTitle = "BBC Micro";
            menu.IsDescriptionFolded = true;
            Dispatcher.UIThread.RunJobs();
            ScrollViewer details = Named<ScrollViewer>(menu, "SideMenuDescriptionDetails");
            Assert.That(details.IsEffectivelyVisible, Is.False, "Folded as saved");

            menu.IsDescriptionFolded = false;
            menu.DescriptionHeight = 60;
            Dispatcher.UIThread.RunJobs();
            Assert.That(details.IsEffectivelyVisible, Is.True);
            Assert.That(details.Bounds.Height, Is.EqualTo(60).Within(0.5), "The saved height");

            // An app that gives no title line keeps the plain part: no arrow, no edge, nothing folds.
            menu.DescriptionTitle = null;
            menu.IsDescriptionFolded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(details.IsEffectivelyVisible, Is.True, "No title line, nothing folds");
            Assert.That(Named<Button>(menu, "SideMenuDescriptionFold").IsEffectivelyVisible, Is.False);
        }
        finally
        {
            window.Close();
        }
    }

    private static void Drag(Thumb edge, double y)
    {
        edge.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(0, y) });
        edge.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Vector = new Vector(0, y) });
    }

    private static bool FindText(Visual under, string part)
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is TextBlock t && t.Text != null && t.Text.Contains(part, System.StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static MenuItem? Entry(ContextMenu menu, string name)
    {
        for (int i = 0; i < menu.Items.Count; i++)
        {
            if (menu.Items[i] is MenuItem m && m.Name == name)
                return m;
        }

        return null;
    }

    private static TextBlock WithClass(Visual under, string name)
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is TextBlock t && t.Classes.Contains(name))
                return t;
        }

        throw new AssertionException("No text with class " + name);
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

    private sealed class Counter : System.Windows.Input.ICommand
    {
        public event System.EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public int Times { get; private set; }

        public object? Parameter { get; private set; }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            Times++;
            Parameter = parameter;
        }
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

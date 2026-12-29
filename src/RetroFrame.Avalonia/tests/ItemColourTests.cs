//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;
using RetroFrame.Avalonia.Controls;
using RetroFrame.Avalonia.Themes;
using Path = Avalonia.Controls.Shapes.Path;

namespace RetroFrame.Avalonia.Tests;

/// <summary>
/// Item colours, icon tiles and side panel rows with an icon (UI style guide sections 2, 3 and 9).
/// </summary>
[TestFixture]
public class ItemColourTests
{
    // The lowest contrast for an icon or a dot (WCAG 2, parts of a picture that carry meaning).
    private const double MinimumForIcon = 3.0;

    /// <summary>
    /// In every theme an item icon reads on its tile, on every background a row or card can have.
    /// </summary>
    [Test]
    public void EveryTheme_ItemIconsAreReadable()
    {
        List<string> low = new List<string>();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        string[] grounds = { ThemeKeys.SidePanel, ThemeKeys.Panel, ThemeKeys.Window, ThemeKeys.Selected, ThemeKeys.Hover };
        ItemColour[] colours = Enum.GetValues<ItemColour>();
        for (int i = 0; i < themes.Count; i++)
        {
            ResourceDictionary rd = ThemeManager.BuildBrushDictionary(themes[i].Palette);
            for (int c = 0; c < colours.Length; c++)
            {
                if (colours[c] == ItemColour.None)
                    continue;
                for (int g = 0; g < grounds.Length; g++)
                {
                    Color tile = Over(Get(rd, ThemeKeys.ItemTile(colours[c])), Get(rd, grounds[g]));
                    Check(low, themes[i].Id + ": " + colours[c] + " on " + grounds[g], Get(rd, ThemeKeys.Item(colours[c])), tile);
                }
            }
        }

        Assert.That(low, Is.Empty, string.Join(Environment.NewLine, low));
    }

    /// <summary>
    /// The on, warning and fault dots can be seen on a side panel row and on a card in every theme.
    /// </summary>
    [Test]
    public void EveryTheme_StatusDotsAreVisible()
    {
        List<string> low = new List<string>();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        string[] grounds = { ThemeKeys.SidePanel, ThemeKeys.Panel };
        string[] dots = { ThemeKeys.Success, ThemeKeys.Warning, ThemeKeys.Fault };
        for (int i = 0; i < themes.Count; i++)
        {
            ResourceDictionary rd = ThemeManager.BuildBrushDictionary(themes[i].Palette);
            for (int d = 0; d < dots.Length; d++)
            {
                for (int g = 0; g < grounds.Length; g++)
                    Check(low, themes[i].Id + ": " + dots[d] + " on " + grounds[g], Get(rd, dots[d]), Get(rd, grounds[g]));
            }
        }

        Assert.That(low, Is.Empty, string.Join(Environment.NewLine, low));
    }

    /// <summary>
    /// No item colour, in any theme, is green, amber or red: those mean status.
    /// </summary>
    [Test]
    public void ItemColours_LeaveOutTheStatusColours()
    {
        List<string> bad = new List<string>();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        ItemColour[] colours = Enum.GetValues<ItemColour>();
        for (int i = 0; i < themes.Count; i++)
        {
            ResourceDictionary rd = ThemeManager.BuildBrushDictionary(themes[i].Palette);
            for (int c = 0; c < colours.Length; c++)
            {
                // Slate is grey; its hue is not seen.
                if (colours[c] == ItemColour.None || colours[c] == ItemColour.Slate)
                    continue;
                double hue = Get(rd, ThemeKeys.Item(colours[c])).ToHsv().H;
                if (hue < 180 || hue > 335)
                    bad.Add(themes[i].Id + ": " + colours[c] + " has hue " + hue);
            }
        }

        Assert.That(bad, Is.Empty, string.Join(Environment.NewLine, bad));
    }

    /// <summary>
    /// The words of a status label are readable on each of its grounds in every theme.
    /// </summary>
    [Test]
    public void EveryTheme_StatusLabelsAreReadable()
    {
        List<string> low = new List<string>();
        IReadOnlyList<ThemeDefinition> themes = ThemeManager.Instance.Themes;
        string[] grounds = { ThemeKeys.Raised, ThemeKeys.SuccessBackground, ThemeKeys.WarningBackground, ThemeKeys.FaultBackground };
        for (int i = 0; i < themes.Count; i++)
        {
            ResourceDictionary rd = ThemeManager.BuildBrushDictionary(themes[i].Palette);
            for (int g = 0; g < grounds.Length; g++)
            {
                double contrast = Contrast.Ratio(Get(rd, ThemeKeys.Text), Over(Get(rd, grounds[g]), Get(rd, ThemeKeys.Panel)));
                if (contrast < 4.5)
                    low.Add(themes[i].Id + ": text on " + grounds[g] + " " + contrast);
            }
        }

        Assert.That(low, Is.Empty, string.Join(Environment.NewLine, low));
    }

    /// <summary>
    /// Every list with columns lets the user resize and sort them, without the app asking for it.
    /// </summary>
    [AvaloniaTest]
    public void ADataGrid_CanBeResizedAndSorted()
    {
        DataGrid grid = new DataGrid();
        Window window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.That(grid.CanUserResizeColumns, Is.True);
            Assert.That(grid.CanUserSortColumns, Is.True);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// A tile without a kind takes the colour it is given.
    /// </summary>
    [AvaloniaTest]
    public void ATileWithoutAKind_TakesItsOwnColour()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Initialize(Application.Current!, "Dark;Light;RetroDark", null);
        ItemTile tile = new ItemTile { Icon = LineIcons.Check, Colour = ItemColour.Teal };
        Window window = new Window { Content = tile };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Color teal = Get(ThemeManager.BuildBrushDictionary(ThemeManager.Instance.Find("RetroDark")!.Palette), ThemeKeys.Item(ItemColour.Teal));
            Assert.That(Stroke((Path)((Border)tile.Children[0]).Child!), Is.EqualTo(teal));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// Every kind has a colour and an icon that can be drawn, and no two RetroAdmin modules or RetroCommander places
    /// share an icon or a colour.
    /// </summary>
    [AvaloniaTest]
    public void EveryKind_HasAColourAndItsOwnIcon()
    {
        ItemKind[] kinds = Enum.GetValues<ItemKind>();
        HashSet<string> icons = new HashSet<string>();
        for (int i = 0; i < kinds.Length; i++)
        {
            if (kinds[i] == ItemKind.None)
                continue;
            Assert.That(ItemKinds.Colour(kinds[i]), Is.Not.EqualTo(ItemColour.None), kinds[i].ToString());
            Assert.That(icons.Add(ItemKinds.Icon(kinds[i])), Is.True, kinds[i] + " shares its icon");
            Rect bounds = LineIcons.Make(ItemKinds.Icon(kinds[i])).Data!.Bounds;
            Assert.That(bounds.Left >= 0 && bounds.Top >= 0 && bounds.Right <= 16 && bounds.Bottom <= 16, Is.True, kinds[i] + " is drawn outside its 16 by 16 square: " + bounds);
        }

        ItemKind[] modules = { ItemKind.Tnfs, ItemKind.Econet, ItemKind.DriveWire, ItemKind.XmsgHub, ItemKind.XmsgNode, ItemKind.CosmosFileServer, ItemKind.DialUp };
        ItemKind[] places = { ItemKind.Drive, ItemKind.UserFolder, ItemKind.Mount, ItemKind.Server };
        AssertDifferentColours(modules);
        AssertDifferentColours(places);
        // RetroTerm's terminal connections, listed together in its side panel.
        ItemKind[] connections = { ItemKind.Telnet, ItemKind.Ssh, ItemKind.RawTcp, ItemKind.Serial, ItemKind.Ibm3270, ItemKind.Gateway };
        AssertDifferentColours(connections);

        // RetroCore's machine families: seven colours for nine, two pairs share on purpose.
        ItemKind[] machines = { ItemKind.HomeComputer, ItemKind.PersonalComputer, ItemKind.Mac, ItemKind.Workstation, ItemKind.Minicomputer, ItemKind.Mainframe, ItemKind.GamesConsole };
        AssertDifferentColours(machines);
        // What stands side by side in a list of files or disks.
        ItemKind[] files = { ItemKind.UserFolder, ItemKind.ProgramFile, ItemKind.TextFile, ItemKind.PictureFile, ItemKind.OtherFile };
        AssertDifferentColours(files);
        ItemKind[] disks = { ItemKind.UserFolder, ItemKind.FloppyDisk, ItemKind.HardDisk };
        AssertDifferentColours(disks);
        Assert.That(ItemKinds.Colour(ItemKind.Terminal), Is.EqualTo(ItemKinds.Colour(ItemKind.Workstation)));
        Assert.That(ItemKinds.Colour(ItemKind.OtherMachine), Is.EqualTo(ItemKinds.Colour(ItemKind.Minicomputer)));
    }

    /// <summary>
    /// Turning "Coloured icons" off takes colour and tile away at once, is saved, and comes back from the saved line.
    /// </summary>
    [AvaloniaTest]
    public void ColouredIcons_AppliesAtOnceAndIsSaved()
    {
        string before = ThemeManager.Instance.SavedChoice;
        string? saved = null;
        ThemeManager.Instance.Initialize(Application.Current!, "Dark;Light;RetroDark", line => saved = line);
        ColouredIconsCheckBox box = new ColouredIconsCheckBox();
        ItemTile tile = new ItemTile { Kind = ItemKind.Tnfs };
        StackPanel content = new StackPanel();
        content.Children.Add(box);
        content.Children.Add(tile);
        Window window = new Window { Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Border ground = (Border)tile.Children[0];
            Path icon = (Path)ground.Child!;
            Assert.That(box.IsChecked, Is.True, "On by default");
            Assert.That(Stroke(icon), Is.EqualTo(Color.Parse("#82C0FF")));
            Assert.That(((ISolidColorBrush)ground.Background!).Color.A, Is.EqualTo(0x26));

            box.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Stroke(icon), Is.EqualTo(Color.Parse(ThemeManager.Instance.Find("RetroDark")!.Palette.Text)));
            Assert.That(ground.Background, Is.Null);
            Assert.That(saved, Is.EqualTo("Dark;Light;RetroDark;PlainIcons"));

            ThemeManager.Instance.Initialize(Application.Current!, saved, null);
            Assert.That(ThemeManager.Instance.ColouredIcons, Is.False);
            ThemeManager.Instance.SetColouredIcons(true, persist: false);
            ThemeManager.Instance.Apply("Light", persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(Stroke(icon), Is.EqualTo(Color.Parse("#0F62B8")), "Each theme has its own shade");
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A section name shows its picture while "Coloured icons" is on and only its name when it is off, at once.
    /// </summary>
    [AvaloniaTest]
    public void SectionPicture_FollowsColouredIcons()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        ThemeManager.Instance.SetColouredIcons(true, persist: false);
        SideNavGroup group = new SideNavGroup { Picture = "🧩", Text = "Modules" };
        Window window = new Window { Content = group };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            TextBlock caption = WithClass<TextBlock>(group, "nav-group");
            Assert.That(caption.Text, Is.EqualTo("🧩  MODULES"));
            ThemeManager.Instance.SetColouredIcons(false, persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(caption.Text, Is.EqualTo("MODULES"));
            ThemeManager.Instance.SetColouredIcons(true, persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(caption.Text, Is.EqualTo("🧩  MODULES"));
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A row with an icon: open it shows tile, name and dot at the end; as a strip the tile with the dot in its corner
    /// and no letters. The group caption becomes a line. The state is in the tooltip. Pictures are saved per theme.
    /// </summary>
    [AvaloniaTest]
    public void Row_OpenAndStrip()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        StackPanel nav = new StackPanel();
        SideNavItem overview = new SideNavItem { Text = "Overview", Icon = LineIcons.Overview, IsSelected = true };
        SideNavGroup group = new SideNavGroup { Text = "Modules" };
        SideNavItem tnfs = new SideNavItem { Text = "TNFS", Kind = ItemKind.Tnfs, Status = ItemStatus.On, StatusText = "running" };
        nav.Children.Add(overview);
        nav.Children.Add(group);
        nav.Children.Add(tnfs);
        ItemKind[] kinds = Enum.GetValues<ItemKind>();
        ItemStatus[] states = Enum.GetValues<ItemStatus>();
        for (int i = 2; i < kinds.Length; i++)
            nav.Children.Add(new SideNavItem { Text = kinds[i].ToString(), Kind = kinds[i], Status = states[i % states.Length] });
        string[] plain = { LineIcons.Users, LineIcons.Shield, LineIcons.Clipboard, LineIcons.Eye, LineIcons.Lock, LineIcons.DiskPack, LineIcons.Chart, LineIcons.Lines, LineIcons.Page, LineIcons.Modules, LineIcons.Pulse, LineIcons.Power };
        nav.Children.Add(new SideNavGroup());
        for (int i = 0; i < plain.Length; i++)
            nav.Children.Add(new SideNavItem { Text = "Plain " + i, Icon = plain[i] });
        AppFrame frame = new AppFrame { AppName = "RetroTest", SidePanel = nav, TitleSubject = new TextBlock { Name = "Subject", Text = "Local server" } };
        Window window = new Window { Width = 700, Height = 1000, Content = frame };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.That(Find(window, "AppName").IsEffectivelyVisible, Is.False, "The app name is not repeated in the title row");
            Assert.That(Find(window, "Subject").IsEffectivelyVisible, Is.True);

            Ellipse rowDot = WithClass<Ellipse>(tnfs, "nav-dot");
            Ellipse cornerDot = WithClass<Ellipse>(tnfs, "tile-dot");
            TextBlock badge = WithClass<TextBlock>(tnfs, "nav-badge");
            ItemTile tile = tnfs.FindDescendantOfType<ItemTile>()!;
            Assert.That(tile.Bounds.Size, Is.EqualTo(new Size(24, 24)));
            Assert.That(rowDot.IsEffectivelyVisible, Is.True, "Open: dot at the end of the row");
            Assert.That(cornerDot.IsEffectivelyVisible, Is.False);
            Assert.That(WithClass<Ellipse>(overview, "nav-dot").IsEffectivelyVisible, Is.False, "No state, no dot");
            Assert.That(WithClass<TextBlock>(group, "nav-group").Text, Is.EqualTo("MODULES"));
            Assert.That(WithClass<Border>(group, "nav-line").IsEffectivelyVisible, Is.False);
            Assert.That(ToolTip.GetTip(tnfs), Is.EqualTo("TNFS - running"));
            // The selected name must be seen in the theme whose selected fill is its accent.
            ThemeManager.Instance.Apply("HighContrast", persist: false);
            Dispatcher.UIThread.RunJobs();
            Assert.That(((ISolidColorBrush)WithClass<TextBlock>(overview, "nav-full").Foreground!).Color, Is.EqualTo(Color.Parse(ThemeManager.Instance.Find("HighContrast")!.Palette.Text)));
            string[] themes = { "RetroDark", "Light", "Nord", "HighContrast" };
            for (int i = 0; i < themes.Length; i++)
            {
                ThemeManager.Instance.Apply(themes[i], persist: false);
                Save(window, "rows-" + themes[i]);
            }

            frame.SidePanelState = SidePanelState.Narrow;
            Dispatcher.UIThread.RunJobs();
            Assert.That(cornerDot.IsEffectivelyVisible, Is.True, "Strip: dot in the icon's corner");
            Assert.That(rowDot.IsEffectivelyVisible, Is.False);
            Assert.That(badge.IsEffectivelyVisible, Is.False, "No letters in the strip");
            Assert.That(WithClass<TextBlock>(group, "nav-group").IsEffectivelyVisible, Is.False);
            Assert.That(WithClass<Border>(group, "nav-line").IsEffectivelyVisible, Is.True);
            double centre = tile.TranslatePoint(new Point(12, 0), window)!.Value.X;
            Assert.That(centre, Is.EqualTo(AppFrame.NarrowWidth / 2).Within(1.0), "The icon is in the middle of the strip");
            Save(window, "strip");
        }
        finally
        {
            window.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    private static void AssertDifferentColours(ItemKind[] kinds)
    {
        HashSet<ItemColour> seen = new HashSet<ItemColour>();
        for (int i = 0; i < kinds.Length; i++)
            Assert.That(seen.Add(ItemKinds.Colour(kinds[i])), Is.True, kinds[i] + " shares its colour");
    }

    private static Color Stroke(Path icon) => ((ISolidColorBrush)icon.Stroke!).Color;

    private static Color Get(ResourceDictionary rd, string key) => ((ISolidColorBrush)rd[key]!).Color;

    // A see-through colour laid over a solid one.
    private static Color Over(Color top, Color ground)
    {
        double a = top.A / 255.0;
        return Color.FromRgb(Mix(top.R, ground.R, a), Mix(top.G, ground.G, a), Mix(top.B, ground.B, a));
    }

    private static byte Mix(byte top, byte ground, double a) => (byte)Math.Round((top * a) + (ground * (1 - a)));

    private static void Check(List<string> low, string what, Color fore, Color ground)
    {
        double ratio = Contrast.Ratio(fore, ground);
        if (ratio < MinimumForIcon)
            low.Add(what + " is " + ratio.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
    }

    private static Control Find(Window window, string name)
    {
        List<Visual> all = new List<Visual>(window.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is Control c && c.Name == name)
                return c;
        }

        throw new AssertionException("No control named " + name);
    }

    private static T WithClass<T>(Control under, string name)
        where T : Control
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is T c && c.Classes.Contains(name))
                return c;
        }

        throw new AssertionException("No " + typeof(T).Name + " with class " + name);
    }

    private static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        string folder = System.IO.Path.Combine(TestContext.CurrentContext.WorkDirectory, "app-frame");
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(folder, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}

//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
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
/// The dialog helper (UI style guide sections 6 and 7): look, buttons, keys and the MCP way of answering.
/// </summary>
[TestFixture]
public class DialogsTests
{
    /// <summary>
    /// A delete: 460 wide, the bin, the danger button first and Cancel last, the app name as title; Enter does it.
    /// </summary>
    [AvaloniaTest]
    public void Delete_LooksAndAnswersAsDrawn()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        Window owner = Owner();
        try
        {
            Task<bool> asked = Dialogs.ConfirmAsync(owner, new DialogRequest
            {
                AppName = "RetroAdmin",
                Kind = DialogKind.Delete,
                Heading = "Delete the user anna?",
                Text = "Her files stay; she can no longer sign in.",
                Buttons = new[] { "Delete" },
            });
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.Exception, Is.Null);
            DialogWindow window = Top();
            Assert.That(window.Title, Is.EqualTo("RetroAdmin"));
            Assert.That(window.Bounds.Width, Is.EqualTo(DialogWindow.DialogWidth));
            Assert.That(window.ButtonWords, Is.EqualTo(new[] { "Delete", "Cancel" }), "Main action first");
            Button delete = Named<Button>(window, "Dialog_Delete");
            Button cancel = Named<Button>(window, "Dialog_Cancel");
            Assert.That(delete.Classes.Contains("danger") && delete.IsDefault, Is.True);
            Assert.That(cancel.IsCancel, Is.True);
            Assert.That(Named<Viewbox>(window, "DialogIcon").Bounds.Width, Is.EqualTo(32));
            Assert.That(cancel.TranslatePoint(new Point(cancel.Bounds.Width, 0), window)!.Value.X, Is.EqualTo(window.Bounds.Width - 16).Within(0.5), "Bottom right");
            Save(window, "dialog-delete-RetroDark");
            ThemeManager.Instance.Apply("Light", persist: false);
            Save(window, "dialog-delete-Light");

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.IsCompleted && asked.Result, Is.True, "Enter deletes");
            Assert.That(Dialogs.Open, Is.Empty);
        }
        finally
        {
            owner.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// Esc and the window's X are the way out: no answer.
    /// </summary>
    [AvaloniaTest]
    public void EscAndClose_AreTheWayOut()
    {
        Window owner = Owner();
        try
        {
            Task<string?> asked = Dialogs.AskAsync(owner, new DialogRequest { AppName = "RetroTest", Heading = "Go on?", Buttons = new[] { "Go on" } });
            Top().KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.IsCompleted, Is.True);
            Assert.That(asked.Result, Is.Null);

            asked = Dialogs.AskAsync(owner, new DialogRequest { AppName = "RetroTest", Heading = "Go on?", Buttons = new[] { "Go on" } });
            Top().Close();
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.Result, Is.Null);
        }
        finally
        {
            owner.Close();
        }
    }

    /// <summary>
    /// The exit questions: Save all, Don't save, Cancel with the list; Save for one; Stop and close in danger style. A
    /// button is pressed by its words, as an MCP server does.
    /// </summary>
    [AvaloniaTest]
    public void ExitQuestions_AndPressByWords()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        Window owner = Owner();
        try
        {
            Task<ExitAnswer> many = Dialogs.AskSaveBeforeClosingAsync(owner, "RetroCore", new[] { "Machine settings: BBC Micro", "Serial ports" });
            DialogWindow window = Top();
            Assert.That(window.ButtonWords, Is.EqualTo(new[] { "Save all", "Don't save", "Cancel" }));
            Assert.That(Named<Border>(window, "DialogList").IsEffectivelyVisible, Is.True);
            Save(window, "dialog-exit-save");
            Assert.That(window.Press("don't SAVE"), Is.True);
            Dispatcher.UIThread.RunJobs();
            Assert.That(many.Result, Is.EqualTo(ExitAnswer.DontSave));

            Task<ExitAnswer> one = Dialogs.AskSaveBeforeClosingAsync(owner, "RetroCore", new[] { "Serial ports" });
            Assert.That(Top().ButtonWords[0], Is.EqualTo("Save"));
            Assert.That(Top().Press("Cancel"), Is.True);
            Dispatcher.UIThread.RunJobs();
            Assert.That(one.Result, Is.EqualTo(ExitAnswer.Cancel));

            Task<bool> stop = Dialogs.AskStopBeforeClosingAsync(owner, "RetroCore", "BBC Micro");
            window = Top();
            Assert.That(window.Heading, Is.EqualTo("Stop BBC Micro and close?"));
            Assert.That(Named<Button>(window, "Dialog_Stop and close").Classes.Contains("danger"), Is.True);
            Save(window, "dialog-exit-stop");
            Assert.That(window.Press("Nonsense"), Is.False);
            Assert.That(window.Press("Stop and close"), Is.True);
            Dispatcher.UIThread.RunJobs();
            Assert.That(stop.Result, Is.True);
        }
        finally
        {
            owner.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A question that asks for a name: the text box starts with the old name, the main button waits while it is empty,
    /// Enter gives the trimmed text, and an MCP server can type and press.
    /// </summary>
    [AvaloniaTest]
    public void AskText_GivesTheName()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("RetroDark", persist: false);
        Window owner = Owner();
        try
        {
            DialogRequest rename = new DialogRequest { AppName = "RetroCommander", Heading = "Rename GAMES.SSD", Input = "GAMES.SSD", Buttons = new[] { "Rename" } };
            Task<string?> asked = Dialogs.AskTextAsync(owner, rename);
            DialogWindow window = Top();
            TextBox box = Named<TextBox>(window, "DialogInput");
            Button main = Named<Button>(window, "Dialog_Rename");
            Assert.That(box.Text, Is.EqualTo("GAMES.SSD"));
            Assert.That(main.IsEnabled, Is.True);
            Save(window, "dialog-ask-text");
            window.InputText = "  ";
            Dispatcher.UIThread.RunJobs();
            Assert.That(main.IsEnabled, Is.False, "Waits for a name");
            Assert.That(window.Press("Rename"), Is.False, "Not even from MCP");
            window.InputText = " ELITE.SSD ";
            Dispatcher.UIThread.RunJobs();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.IsCompleted, Is.True);
            Assert.That(asked.Result, Is.EqualTo("ELITE.SSD"));

            asked = Dialogs.AskTextAsync(owner, new DialogRequest { AppName = "RetroCommander", Heading = "New folder", Buttons = new[] { "Create" } });
            Assert.That(Named<Button>(Top(), "Dialog_Create").IsEnabled, Is.False, "Empty to start with");
            Top().InputText = "DISCS";
            Assert.That(Top().Press("cancel"), Is.True);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.Result, Is.Null, "The way out gives no text");
        }
        finally
        {
            owner.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A safe button can take Enter instead of the main action, and a block of fixed-width text shows in a box (an SSH
    /// host key question, made safe: Enter rejects). A name that matches no button fails at once.
    /// </summary>
    [AvaloniaTest]
    public void EnterButtonAndCode()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("Dark", persist: false);
        Window owner = Owner();
        try
        {
            Task<string?> asked = Dialogs.AskAsync(owner, new DialogRequest
            {
                AppName = "RetroTerm",
                Heading = "Trust this host key?",
                Text = "The server sent a key this computer has not seen before.",
                Code = "SHA256:nThbg6kXUpJWGl7E1IGOCspRomTxdCARLviKw6E5SY8",
                Buttons = new[] { "Trust", "Reject" },
                Danger = true,
                EnterButton = "Reject",
                Cancel = null,
            });
            DialogWindow window = Top();
            Assert.That(Named<Button>(window, "Dialog_Reject").IsDefault, Is.True);
            Assert.That(Named<Button>(window, "Dialog_Trust").IsDefault, Is.False);
            Assert.That(Named<Border>(window, "DialogCode").IsEffectivelyVisible, Is.True);
            Save(window, "dialog-code-Dark");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.Result, Is.EqualTo("Reject"), "Enter takes the safe choice");

            Task<string?> wrong = Dialogs.AskAsync(owner, new DialogRequest { Heading = "x", Buttons = new[] { "Go" }, EnterButton = "Nope" });
            Assert.That(wrong.Exception?.InnerException, Is.InstanceOf<System.ArgumentException>(), "A wrong name fails at once");
        }
        finally
        {
            owner.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    /// <summary>
    /// A long list scrolls inside its box, so the buttons stay where they are; a long line wraps and nothing of it is cut
    /// off. The list can be scrolled with the keys, and Enter still does the main action.
    /// </summary>
    [AvaloniaTest]
    public void LongList_ScrollsAndWraps()
    {
        string before = ThemeManager.Instance.SavedChoice;
        ThemeManager.Instance.Apply("Light", persist: false);
        Window owner = Owner();
        try
        {
            string[] items = new string[300];
            for (int i = 0; i < items.Length; i++)
                items[i] = "/C/Program " + (i + 1) + ": will be repaired";
            items[1] = "/A folder with a long name/Another folder with a long name/A program with a long name: nothing but a virus, will be deleted";
            Task<string?> asked = Dialogs.AskAsync(owner, new DialogRequest { AppName = "AmigaVirusScan", Heading = "Repair 300 files?", Items = items, Buttons = new[] { "Repair" } });
            DialogWindow window = Top();
            ScrollViewer scroll = Named<ScrollViewer>(window, "DialogListScroll");
            Assert.That(window.Bounds.Height, Is.LessThan(500), "Fits a small screen");
            Assert.That(scroll.Extent.Height, Is.GreaterThan(scroll.Viewport.Height), "The rest is reached by scrolling");
            Assert.That(Line(window, items[1])!.Bounds.Height, Is.GreaterThan(Line(window, items[0])!.Bounds.Height * 1.5), "The long line wraps");
            Save(window, "dialog-long-list-Light");

            scroll.Focus();
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            TextBlock? last = Line(window, items[299]);
            Assert.That(last, Is.Not.Null, "End shows the last one");
            double bottom = last!.TranslatePoint(new Point(0, last.Bounds.Height), scroll)!.Value.Y;
            Assert.That(bottom, Is.LessThanOrEqualTo(scroll.Bounds.Height + 0.5), "The whole last line is in view");
            ThemeManager.Instance.Apply("RetroDark", persist: false);
            Save(window, "dialog-long-list-end-RetroDark");

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(asked.Result, Is.EqualTo("Repair"));

            // A short list is as high as its lines, and Tab does not stop at it.
            _ = Dialogs.AskAsync(owner, new DialogRequest { AppName = "AmigaVirusScan", Heading = "Repair 2 files?", Items = new[] { "one", "two" }, Buttons = new[] { "Repair" } });
            scroll = Named<ScrollViewer>(Top(), "DialogListScroll");
            Assert.That(scroll.Extent.Height, Is.LessThanOrEqualTo(scroll.Viewport.Height));
            Assert.That(scroll.Focusable, Is.False);
            Top().Press("Cancel");
        }
        finally
        {
            owner.Close();
            ThemeManager.Instance.Initialize(Application.Current!, before, null);
        }
    }

    private static TextBlock? Line(Visual under, string text)
    {
        List<Visual> all = new List<Visual>(under.GetVisualDescendants());
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is TextBlock block && block.Text == text)
                return block;
        }

        return null;
    }

    private static Window Owner()
    {
        Window owner = new Window { Width = 800, Height = 600 };
        owner.Show();
        Dispatcher.UIThread.RunJobs();
        return owner;
    }

    private static DialogWindow Top()
    {
        Dispatcher.UIThread.RunJobs();
        Assert.That(Dialogs.Open, Is.Not.Empty, "A window is open");
        return Dialogs.Open[Dialogs.Open.Count - 1];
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

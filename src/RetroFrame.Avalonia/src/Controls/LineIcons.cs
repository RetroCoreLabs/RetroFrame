//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The one icon set of every Retro app: line drawings on a 16 by 16 grid, coloured by the theme.
/// </summary>
/// <remarks>
/// UI style guide section 11: one vector icon set, drawn as lines, 16 in size, never emoji or text characters.
/// Each icon is path data drawn with a 1.5 px stroke and no fill. <see cref="Make"/> builds a shape whose stroke
/// is the theme's text colour, or the colour a style sets (for example accent while chosen).
/// </remarks>
public static class LineIcons
{
    /// <summary>
    /// A painter's palette with three paint dots: the theme picker button.
    /// </summary>
    public const string Palette =
        "M8,2 C4.7,2 2,4.7 2,8 C2,11.3 4.7,14 8,14 C8.9,14 9.4,13.4 9.4,12.7 C9.4,12 9,11.7 9,11.1 "
        + "C9,10.5 9.5,10 10.1,10 L11.5,10 C12.9,10 14,8.9 14,7.5 C14,4.5 11.3,2 8,2 Z "
        + "M5,7.2 L5,7.3 M7.5,4.8 L7.5,4.9 M10.5,5.6 L10.5,5.7";

    /// <summary>
    /// A sun: the light mode.
    /// </summary>
    public const string Sun =
        "M5,8 A3,3 0 1 1 11,8 A3,3 0 1 1 5,8 Z M8,1 L8,2.5 M8,13.5 L8,15 M1,8 L2.5,8 M13.5,8 L15,8 "
        + "M3,3 L4.1,4.1 M11.9,11.9 L13,13 M3,13 L4.1,11.9 M11.9,4.1 L13,3";

    /// <summary>
    /// A crescent moon: the dark mode.
    /// </summary>
    public const string Moon = "M13.5,9.6 A5.8,5.8 0 1 1 6.4,2.5 A4.6,4.6 0 0 0 13.5,9.6 Z";

    /// <summary>
    /// A monitor on a stand: follow the operating system.
    /// </summary>
    public const string Monitor = "M2,3 L14,3 L14,11 L2,11 Z M5.5,14 L10.5,14 M8,11 L8,14";

    /// <summary>
    /// A check mark: the chosen item.
    /// </summary>
    public const string Check = "M3,8.5 L6.5,12 L13,4.5";

    /// <summary>
    /// A window with a panel on its left: show, narrow or hide the side panel.
    /// </summary>
    public const string SidePanel = "M2,3 L14,3 L14,13 L2,13 Z M6,3 L6,13";

    /// <summary>
    /// A cross: close a tab.
    /// </summary>
    public const string Close = "M4.5,4.5 L11.5,11.5 M11.5,4.5 L4.5,11.5";

    /// <summary>
    /// A gear with eight teeth and a hole: settings. (The first version was a circle with rays and looked like the
    /// sun of the Light mode.)
    /// </summary>
    public const string Gear =
        "M12.9,6.9 L14.7,7.1 L14.7,8.9 L12.9,9.1 L12.2,10.7 L13.4,12.1 L12.1,13.4 L10.7,12.2 L9.1,12.9 L8.9,14.7 "
        + "L7.1,14.7 L6.9,12.9 L5.3,12.2 L3.9,13.4 L2.6,12.1 L3.8,10.7 L3.1,9.1 L1.3,8.9 L1.3,7.1 L3.1,6.9 L3.8,5.3 "
        + "L2.6,3.9 L3.9,2.6 L5.3,3.8 L6.9,3.1 L7.1,1.3 L8.9,1.3 L9.1,3.1 L10.7,3.8 L12.1,2.6 L13.4,3.9 L12.2,5.3 Z "
        + "M5.8,8 A2.2,2.2 0 1 1 10.2,8 A2.2,2.2 0 1 1 5.8,8 Z";

    /// <summary>
    /// A folder on a network foot: the TNFS server.
    /// </summary>
    public const string Tnfs =
        "M2,3 L6,3 L7.5,4.5 L14,4.5 L14,11 L2,11 Z M8,11 L8,14 M5.5,14 L10.5,14";

    /// <summary>
    /// Three stations joined by lines: Econet.
    /// </summary>
    public const string Network =
        "M1.8,8 A1.5,1.5 0 1 1 4.8,8 A1.5,1.5 0 1 1 1.8,8 Z M11.2,3.3 A1.5,1.5 0 1 1 14.2,3.3 A1.5,1.5 0 1 1 "
        + "11.2,3.3 Z M11.2,12.7 A1.5,1.5 0 1 1 14.2,12.7 A1.5,1.5 0 1 1 11.2,12.7 Z M4.8,8 L8,8 M11.4,4.1 "
        + "L8,8 L11.4,11.9";

    /// <summary>
    /// A plug with its cable: DriveWire.
    /// </summary>
    public const string Plug =
        "M6,1.5 L6,5.5 M10,1.5 L10,5.5 M4,5.5 L12,5.5 L12,9.5 L4,9.5 Z M8,9.5 L8,12 A2,2 0 0 1 6,14 L4,14";

    /// <summary>
    /// A centre with four arms: the XMSG hub.
    /// </summary>
    public const string Hub =
        "M6,8 A2,2 0 1 1 10,8 A2,2 0 1 1 6,8 Z M1.7,2.7 A1,1 0 1 1 3.7,2.7 A1,1 0 1 1 1.7,2.7 Z M1.7,13.3 "
        + "A1,1 0 1 1 3.7,13.3 A1,1 0 1 1 1.7,13.3 Z M12.3,2.7 A1,1 0 1 1 14.3,2.7 A1,1 0 1 1 12.3,2.7 Z "
        + "M12.3,13.3 A1,1 0 1 1 14.3,13.3 A1,1 0 1 1 12.3,13.3 Z M3.6,3.6 L6.4,6.4 M12.4,3.6 L9.6,6.4 "
        + "M3.6,12.4 L6.4,9.6 M12.4,12.4 L9.6,9.6";

    /// <summary>
    /// A machine screen with a title line: the XMSG node.
    /// </summary>
    public const string Screen =
        "M2,3 L14,3 L14,11 L2,11 Z M2,6 L14,6 M8,11 L8,14 M5.5,14 L10.5,14";

    /// <summary>
    /// Two server boxes on a foot: the COSMOS file server.
    /// </summary>
    public const string FileServer =
        "M2.5,2 L13.5,2 L13.5,6 L2.5,6 Z M2.5,7.5 L13.5,7.5 L13.5,11.5 L2.5,11.5 Z M5.3,4 L5.4,4 M5.3,9.5 "
        + "L5.4,9.5 M5.5,14 L10.5,14";

    /// <summary>
    /// A telephone handset: dial-up.
    /// </summary>
    public const string Phone =
        "M3.3,2.7 L6,2.7 L7.3,6 L5.7,7 A7,7 0 0 0 9,10.3 L10,8.7 L13.3,10 L13.3,12.7 A1.3,1.3 0 0 1 12,14 "
        + "A10.7,10.7 0 0 1 2,4 A1.3,1.3 0 0 1 3.3,2.7 Z";

    /// <summary>
    /// A disk drive: a drive of this computer.
    /// </summary>
    public const string Drive =
        "M1.5,5 L14.5,5 L14.5,11 L1.5,11 Z M4,8 L8,8 M11.5,8 L11.6,8";

    /// <summary>
    /// A folder.
    /// </summary>
    public const string Folder =
        "M2,3 L6,3 L7.5,4.5 L14,4.5 L14,13 L2,13 Z";

    /// <summary>
    /// An arrow into a drive: a mounted volume.
    /// </summary>
    public const string Mount =
        "M2,8.5 L14,8.5 L14,13.5 L2,13.5 Z M8,1.5 L8,6.5 M6,4.5 L8,6.5 L10,4.5 M4.7,11 L4.8,11";

    /// <summary>
    /// Two stacked units: volumes, a server.
    /// </summary>
    public const string Volumes =
        "M2,2.7 L14,2.7 L14,7 L2,7 Z M2,9 L14,9 L14,13.3 L2,13.3 Z M4.7,4.9 L4.8,4.9 M4.7,11.2 L4.8,11.2";

    /// <summary>
    /// Four squares: the overview.
    /// </summary>
    public const string Overview =
        "M2,2 L6.7,2 L6.7,6.7 L2,6.7 Z M2,9.3 L6.7,9.3 L6.7,14 L2,14 Z M9.3,2 L14,2 L14,6.7 L9.3,6.7 Z "
        + "M9.3,9.3 L14,9.3 L14,14 L9.3,14 Z";

    /// <summary>
    /// Two people: users and groups.
    /// </summary>
    public const string Users =
        "M4,5.3 A2,2 0 1 1 8,5.3 A2,2 0 1 1 4,5.3 Z M2,13.3 A4,4 0 0 1 10,13.3 M9.7,6 A1.6,1.6 0 1 1 12.9,6 "
        + "A1.6,1.6 0 1 1 9.7,6 Z M10.8,9.4 A3.4,3.4 0 0 1 14,13.3";

    /// <summary>
    /// A shield: the firewall.
    /// </summary>
    public const string Shield =
        "M8,2 L13.3,4 L13.3,8 C13.3,11.3 11,13.3 8,14 C5,13.3 2.7,11.3 2.7,8 L2.7,4 Z";

    /// <summary>
    /// A clipboard: limits and audit.
    /// </summary>
    public const string Clipboard =
        "M3.3,2 L12.7,2 L12.7,14 L3.3,14 Z M6,2 L6,4 L10,4 L10,2 M6,7.3 L10,7.3 M6,10 L8.7,10";

    /// <summary>
    /// An eye: who sees what.
    /// </summary>
    public const string Eye =
        "M1.3,8 C3.5,4.5 5.5,3.3 8,3.3 C10.5,3.3 12.5,4.5 14.7,8 C12.5,11.5 10.5,12.7 8,12.7 C5.5,12.7 "
        + "3.5,11.5 1.3,8 Z M6,8 A2,2 0 1 1 10,8 A2,2 0 1 1 6,8 Z";

    /// <summary>
    /// A padlock: files and rights.
    /// </summary>
    public const string Lock =
        "M3.3,7.3 L12.7,7.3 L12.7,14 L3.3,14 Z M5.3,7.3 L5.3,5.3 A2.7,2.7 0 0 1 10.7,5.3 L10.7,7.3";

    /// <summary>
    /// A stack of platters: disk packs.
    /// </summary>
    public const string DiskPack =
        "M2.7,4 A5.3,2 0 1 1 13.3,4 A5.3,2 0 1 1 2.7,4 Z M2.7,4 L2.7,12 A5.3,2 0 0 0 13.3,12 L13.3,4 M2.7,8 "
        + "A5.3,2 0 0 0 13.3,8";

    /// <summary>
    /// A rising line over a base line: telemetry.
    /// </summary>
    public const string Chart =
        "M2,13.3 L14,13.3 M3.3,10.7 L6,6.7 L8.7,8.7 L12.7,3.3";

    /// <summary>
    /// Lines of text: the log.
    /// </summary>
    public const string Lines =
        "M2.7,3.3 L13.3,3.3 M2.7,6.7 L13.3,6.7 M2.7,10 L9.3,10 M2.7,13.3 L7.3,13.3";

    /// <summary>
    /// A sheet with a folded corner: a file.
    /// </summary>
    public const string Page =
        "M4,2 L9.5,2 L12.5,5 L12.5,14 L4,14 Z M9.5,2 L9.5,5 L12.5,5";

    /// <summary>
    /// Three squares and a plus: modules.
    /// </summary>
    public const string Modules =
        "M2,2 L7,2 L7,7 L2,7 Z M9,2 L14,2 L14,7 L9,7 Z M2,9 L7,9 L7,14 L2,14 Z M11.5,9 L11.5,14 M9,11.5 "
        + "L14,11.5";

    /// <summary>
    /// A heartbeat line: a monitor page.
    /// </summary>
    public const string Pulse =
        "M1.5,8 L4.7,8 L6.7,3 L9.3,13 L11.3,8 L14.5,8";

    /// <summary>
    /// A small arrow down: opens a list.
    /// </summary>
    public const string ChevronDown =
        "M4,6 L8,10 L12,6";

    /// <summary>
    /// A small arrow left: scrolls back.
    /// </summary>
    public const string ChevronLeft = "M10,4 L6,8 L10,12";

    /// <summary>
    /// A small arrow right: scrolls on.
    /// </summary>
    public const string ChevronRight = "M6,4 L10,8 L6,12";

    /// <summary>
    /// A plus: adds one more (a new tab).
    /// </summary>
    public const string Plus = "M8,3 L8,13 M3,8 L13,8";

    /// <summary>
    /// A keyboard seen from above: two rows of keys and a long space bar (the virtual keyboard).
    /// </summary>
    public const string Keyboard =
        "M2,3.5 L14,3.5 A1,1 0 0 1 15,4.5 L15,11.5 A1,1 0 0 1 14,12.5 L2,12.5 A1,1 0 0 1 1,11.5 L1,4.5 A1,1 0 0 1 2,3.5 Z M3.5,6 L3.6,6 M6,6 L6.1,6 M8.5,6 L8.6,6 M11,6 L11.1,6 M12.5,6 L12.6,6 M4.75,8 L4.85,8 M7.25,8 L7.35,8 M9.75,8 L9.85,8 M12,8 L12.1,8 M5,10.25 L11,10.25";

    /// <summary>
    /// An arrow leaving a box up to the right: open in its own window.
    /// </summary>
    public const string PopOut =
        "M7,2.5 L2.5,2.5 L2.5,13.5 L13.5,13.5 L13.5,9 M9.5,2.5 L13.5,2.5 L13.5,6.5 M13.5,2.5 L7.5,8.5";

    /// <summary>
    /// An arrow going into a box down to the left: back to the main window.
    /// </summary>
    public const string PutBack =
        "M7,2.5 L2.5,2.5 L2.5,13.5 L13.5,13.5 L13.5,9 M13.5,2.5 L7.5,8.5 M7.5,4.5 L7.5,8.5 L11.5,8.5";

    /// <summary>
    /// A triangle with an exclamation mark: a question that needs care, or a stop.
    /// </summary>
    public const string WarningSign =
        "M8,1.8 L15,14 L1,14 Z M8,6 L8,9.5 M8,11.8 L8,11.9";

    /// <summary>
    /// A circle with a cross: something failed.
    /// </summary>
    public const string ErrorSign =
        "M1.5,8 A6.5,6.5 0 1 1 14.5,8 A6.5,6.5 0 1 1 1.5,8 Z M5.5,5.5 L10.5,10.5 M10.5,5.5 L5.5,10.5";

    /// <summary>
    /// A bin: delete.
    /// </summary>
    public const string Bin =
        "M2,4 L14,4 M6,4 L6,2 L10,2 L10,4 M3.5,4 L4.5,14.5 L11.5,14.5 L12.5,4 M6.5,7 L6.5,12 M9.5,7 L9.5,12";

    /// <summary>
    /// A circle with an i: for your information.
    /// </summary>
    public const string InfoSign =
        "M1.5,8 A6.5,6.5 0 1 1 14.5,8 A6.5,6.5 0 1 1 1.5,8 Z M8,7.2 L8,11.5 M8,4.6 L8,4.7";

    /// <summary>
    /// Two arrows to the left: make the side panel a strip.
    /// </summary>
    public const string ChevronsLeft =
        "M7.5,4 L3.5,8 L7.5,12 M12.5,4 L8.5,8 L12.5,12";

    /// <summary>
    /// Two arrows to the right: open the side panel.
    /// </summary>
    public const string ChevronsRight =
        "M3.5,4 L7.5,8 L3.5,12 M8.5,4 L12.5,8 L8.5,12";

    /// <summary>
    /// The on/off sign: turn on.
    /// </summary>
    public const string Power =
        "M8,1.5 L8,7.5 M4.6,4.2 A5.5,5.5 0 1 0 11.4,4.2";

    /// <summary>
    /// Builds an icon shape: 16 by 16, 1.5 px line, no fill, class <c>line-icon</c> so styles can colour it.
    /// </summary>
    /// <param name="data">
    /// One of the path constants of this class.
    /// </param>
    /// <returns>
    /// The shape, ready to put in a button.
    /// </returns>
    public static Path Make(string data)
    {
        Path path = new Path
        {
            Data = Geometry.Parse(data),
            Width = 16,
            Height = 16,
            Stretch = Stretch.None,
            StrokeThickness = 1.5,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        path.Classes.Add("line-icon");
        return path;
    }

    /// <summary>
    /// A terminal prompt: a screen with a chevron and a cursor line (a Telnet connection).
    /// </summary>
    public const string Prompt =
        "M2,3 L14,3 L14,13 L2,13 Z M4.5,6 L7,8 L4.5,10 M8,10.5 L11.5,10.5";

    /// <summary>
    /// A key (an SSH connection).
    /// </summary>
    public const string Key =
        "M1.5,8 A3,3 0 1 1 7.5,8 A3,3 0 1 1 1.5,8 Z M7.5,8 L14.5,8 M12.5,8 L12.5,10.5 M14.5,8 L14.5,10";

    /// <summary>
    /// Two arrows going opposite ways (a plain TCP connection).
    /// </summary>
    public const string Arrows =
        "M2,5.5 L12,5.5 M9.5,3 L12,5.5 L9.5,8 M14,10.5 L4,10.5 M6.5,8 L4,10.5 L6.5,13";

    /// <summary>
    /// A nine-pin serial connector (a serial port).
    /// </summary>
    public const string SerialPort =
        "M1.5,4.5 L14.5,4.5 L12.5,11.5 L3.5,11.5 Z M4.5,7 L5,7 M7.75,7 L8.25,7 M11,7 L11.5,7 M6,9.3 L6.5,9.3 M9.5,9.3 L10,9.3";

    /// <summary>
    /// A block-mode terminal: a screen with a block cursor over its keyboard (IBM 3270).
    /// </summary>
    public const string BlockTerminal =
        "M2,2 L14,2 L14,10 L2,10 Z M4.5,5 L7.5,5 L7.5,7.5 L4.5,7.5 Z M3,12 L13,12 L13,14.5 L3,14.5 Z";

    /// <summary>
    /// An arch (a gateway between two networks).
    /// </summary>
    public const string Gateway =
        "M1.5,13.5 L14.5,13.5 M3,13.5 L3,7.5 A5,5 0 0 1 13,7.5 L13,13.5 M8,1.5 L8,2.5";

    /// <summary>
    /// A keyboard computer: a wedge with keys (a home computer).
    /// </summary>
    public const string HomeComputer =
        "M1.5,6 L14.5,6 L15,12 L1,12 Z M3.5,8.5 L12.5,8.5 M5,10.3 L11,10.3";

    /// <summary>
    /// A screen beside a tower case (a personal computer).
    /// </summary>
    public const string PersonalComputer =
        "M1.5,3 L10,3 L10,10 L1.5,10 Z M4,13 L7.5,13 M5.75,10 L5.75,13 M11.5,3 L14.5,3 L14.5,13 L11.5,13 Z M12.5,5 L13.5,5";

    /// <summary>
    /// A compact all-in-one with its screen at the top (a Mac).
    /// </summary>
    public const string CompactMac =
        "M3.5,1.5 L12.5,1.5 L12.5,14.5 L3.5,14.5 Z M5,3.5 L11,3.5 L11,8.5 L5,8.5 Z M5.5,11.5 L8,11.5";

    /// <summary>
    /// A wide screen on a flat box (a workstation).
    /// </summary>
    public const string Workstation =
        "M1,2 L15,2 L15,10 L1,10 Z M3,13.5 L13,13.5 L13,15 L3,15 Z M8,10 L8,13.5";

    /// <summary>
    /// One cabinet with drawers (a minicomputer).
    /// </summary>
    public const string Minicomputer =
        "M4,1.5 L12,1.5 L12,14.5 L4,14.5 Z M4,5 L12,5 M4,8.5 L12,8.5 M6,3.25 L7,3.25 M6,6.75 L7,6.75 M9.5,11.5 L10.5,11.5";

    /// <summary>
    /// A row of three cabinets (a mainframe).
    /// </summary>
    public const string Mainframe =
        "M1,3 L5,3 L5,14 L1,14 Z M6,3 L10,3 L10,14 L6,14 Z M11,3 L15,3 L15,14 L11,14 Z M2.5,6 L3.5,6 M7.5,6 L8.5,6 M12.5,6 L13.5,6";

    /// <summary>
    /// A screen with lines of text above its keyboard (a terminal).
    /// </summary>
    public const string Terminal =
        "M3,1.5 L13,1.5 L13,10 L3,10 Z M5,4 L9,4 M5,6 L11,6 M1.5,12.5 L14.5,12.5 L14.5,14.5 L1.5,14.5 Z";

    /// <summary>
    /// A game pad (a games console).
    /// </summary>
    public const string Gamepad =
        "M4,5 L12,5 A3.5,3.5 0 0 1 12,12 L4,12 A3.5,3.5 0 0 1 4,5 Z M4.5,7.5 L4.5,9.5 M3.5,8.5 L5.5,8.5 M11,8 L11.01,8 M12.5,9.5 L12.51,9.5";

    /// <summary>
    /// A chip with its legs (any other machine).
    /// </summary>
    public const string Chip =
        "M4,4 L12,4 L12,12 L4,12 Z M6,1.5 L6,4 M10,1.5 L10,4 M6,12 L6,14.5 M10,12 L10,14.5 M1.5,6 L4,6 M1.5,10 L4,10 M12,6 L14.5,6 M12,10 L14.5,10";

    /// <summary>
    /// A floppy disk with its shutter and label.
    /// </summary>
    public const string Floppy =
        "M2.5,2.5 L11.5,2.5 L13.5,4.5 L13.5,13.5 L2.5,13.5 Z M5,2.5 L5,6 L10.5,6 L10.5,2.5 M4.5,13.5 L4.5,9 L11.5,9 L11.5,13.5";

    /// <summary>
    /// A hard disk: a box with its platter and arm.
    /// </summary>
    public const string HardDisk =
        "M3,2 L13,2 L13,14 L3,14 Z M4.7,6.5 A3.3,3.3 0 1 1 11.3,6.5 A3.3,3.3 0 1 1 4.7,6.5 Z M8,6.5 L8.01,6.5 M5,12 L8,8.5";

    /// <summary>
    /// A folder that is open: the one whose content is shown.
    /// </summary>
    public const string FolderOpen =
        "M2,12.5 L2,3 L6,3 L7.5,4.5 L12.5,4.5 L12.5,6.5 M2,12.5 L4,6.5 L15,6.5 L13,12.5 Z";

    /// <summary>
    /// A sheet with a triangle on it: a program.
    /// </summary>
    public const string ProgramPage =
        "M4,2 L9.5,2 L12.5,5 L12.5,14 L4,14 Z M9.5,2 L9.5,5 L12.5,5 M6.7,7.3 L10.2,9.5 L6.7,11.7 Z";

    /// <summary>
    /// A sheet with lines on it: a text.
    /// </summary>
    public const string TextPage =
        "M4,2 L9.5,2 L12.5,5 L12.5,14 L4,14 Z M9.5,2 L9.5,5 L12.5,5 M6,7.5 L10.5,7.5 M6,9.5 L10.5,9.5 M6,11.5 L9,11.5";

    /// <summary>
    /// A frame with a hill and a sun: a picture.
    /// </summary>
    public const string Picture =
        "M2,3 L14,3 L14,13 L2,13 Z M2,11 L6,7 L9,10 L11,8 L14,11 M10.5,5.5 L10.51,5.5";

    /// <summary>
    /// Two joined notes: music or a sound.
    /// </summary>
    public const string Note =
        "M6,12 L6,3.5 L13,2.5 L13,11 M2.5,12 A1.75,1.75 0 1 1 6,12 A1.75,1.75 0 1 1 2.5,12 Z M9.5,11 A1.75,1.75 0 1 1 13,11 A1.75,1.75 0 1 1 9.5,11 Z";

    /// <summary>
    /// A box with a lid: a packed file.
    /// </summary>
    public const string Box =
        "M2,3 L14,3 L14,6 L2,6 Z M3,6 L3,13 L13,13 L13,6 M6.5,8.5 L9.5,8.5";
}

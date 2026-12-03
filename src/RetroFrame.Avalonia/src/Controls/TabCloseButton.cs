//
// SPDX-License-Identifier: MIT
// Copyright (c) 1985-2026 Ronny Hansen
// RetroCore Labs — https://github.com/RetroCoreLabs
// RetroFrame - One look for every Retro desktop app
//

using System;
using Avalonia.Automation;
using Avalonia.Controls;

namespace RetroFrame.Avalonia.Controls;

/// <summary>
/// The close button of a tab, the same in every tab row (UI style guide section 1).
/// </summary>
/// <remarks>
/// <see cref="LineIcons.Close"/> 16 in a 24 square with a round hover fill, tooltip "Close (Ctrl+W)". It shows on the
/// active tab always and on other tabs while hovered; hidden, it keeps its space, so tabs do not change width. For that,
/// the panel holding one tab has the class <c>tab-host</c>, plus <c>chosen</c> while it is the active tab. PageTabs
/// does this; another tab row does the same.
/// </remarks>
public sealed class TabCloseButton : Button
{
    /// <summary>
    /// The tooltip.
    /// </summary>
    public const string Tip = "Close (Ctrl+W)";

    /// <summary>
    /// Initializes a new instance of the <see cref="TabCloseButton"/> class.
    /// </summary>
    public TabCloseButton()
    {
        Content = LineIcons.Make(LineIcons.Close);
        Classes.Add("icon-button");
        Classes.Add("tab-close");
        ToolTip.SetTip(this, Tip);
    }

    /// <summary>
    /// Gets or sets the tab's title, so a screen reader says "Close" and the title.
    /// </summary>
    public string Title
    {
        get => AutomationProperties.GetName(this) ?? string.Empty;
        set => AutomationProperties.SetName(this, "Close " + value);
    }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(Button);
}

#!/usr/bin/env bash
#
# SPDX-License-Identifier: MIT
# Copyright (c) 1985-2026 Ronny Hansen
# RetroCore Labs
#
# Tests the packaging scripts with small stand-in programs: packs them, looks at what came out, and on
# Linux installs them in a home folder of its own and removes them again. Run it on Linux and on
# macOS; each tests its own script and the Windows one. Ends with "all good", or stops at the fault.
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
icon="$here/../nuget-icon.png"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

fail() { echo "FAILED: $*" >&2; exit 1; }
# refuses TEXT COMMAND...: the command must fail and say TEXT.
refuses() {
    local text="$1" said; shift
    if said=$("$@" 2>&1); then fail "should have been refused: $*"; fi
    case "$said" in *"$text"*) ;; *) echo "$said"; fail "expected it to say: $text" ;; esac
}

from="$work/from"
mkdir "$from"
for name in Toy.Desktop Toy.Monitor.Desktop toyswitch toypad; do
    printf '#!/bin/sh\necho "%s runs"\n' "$name" > "$from/$name"
done
toy=(--window 'Toy.Desktop|Toy|io.github.retrocorelabs.toy|A toy & more'
    --window 'Toy.Monitor.Desktop|Toy Monitor|io.github.retrocorelabs.toymonitor|Watches the toy')
both=(--command toyswitch --command toypad)

echo "--- Windows"
bash "$here/package-windows.sh" --from "$from" "${toy[@]}" "${both[@]}" --output "$work/toy.zip"
refuses "does not hold exactly" bash "$here/package-windows.sh" --from "$from" "${toy[@]}" --command toyswitch --output "$work/no.zip"
refuses "FILE|PRODUCT|ID|DESCRIPTION" bash "$here/package-windows.sh" --from "$from" --window Toy.Desktop --output "$work/no.zip"

if [ "$(uname)" = Darwin ]; then
    echo "--- macOS"
    bash "$here/package-macos.sh" --from "$from" "${toy[@]}" "${both[@]}" --version 1.2.3-rc1 --min-macos 15.0 \
        --icon-png "$icon" --output "$work/toy.tar.gz"
    mkdir "$work/out"
    tar -xzf "$work/toy.tar.gz" -C "$work/out"
    plist="$work/out/Toy Monitor.app/Contents/Info.plist"
    [ "$(plutil -extract CFBundleDisplayName raw "$plist")" = "Toy Monitor" ] || fail "the bundle's name"
    [ "$(plutil -extract CFBundleVersion raw "$plist")" = 1.2.3 ] || fail "the bundle's version"
    [ -s "$work/out/Toy Monitor.app/Contents/Resources/Toy Monitor.icns" ] || fail "the bundle's icon"
    [ "$("$work/out/Toy.app/Contents/MacOS/Toy.Desktop")" = "Toy.Desktop runs" ] || fail "the window program"
    [ "$("$work/out/toypad")" = "toypad runs" ] || fail "the command-line program"
    # One program and no command-line program.
    rm "$from/Toy.Monitor.Desktop" "$from/toyswitch" "$from/toypad"
    bash "$here/package-macos.sh" --from "$from" "${toy[@]:0:2}" --version 1.2.3 --min-macos 15.0 \
        --icon-png "$icon" --output "$work/one.tar.gz"
else
    echo "--- Linux"
    bash "$here/package-linux.sh" --from "$from" "${toy[@]}" "${both[@]}" --icon-png "$icon" --output "$work/toy.tar.gz"
    mkdir "$work/out" "$work/a home"
    tar -xzf "$work/toy.tar.gz" -C "$work/out"
    export HOME="$work/a home"
    "$work/out/install.sh"
    [ "$(find "$HOME" -type f | wc -l)" -eq 8 ] || fail "expected 4 programs, 2 icons and 2 menu entries"
    entry="$HOME/.local/share/applications/io.github.retrocorelabs.toymonitor.desktop"
    grep -qx "Exec=\"$HOME/.local/bin/Toy.Monitor.Desktop\" %f" "$entry" || { cat "$entry"; fail "the menu entry's program"; }
    grep -qx 'Icon=toy-monitor' "$entry" || fail "the menu entry's icon"
    grep -qx 'Comment=A toy & more' "$HOME/.local/share/applications/io.github.retrocorelabs.toy.desktop" || fail "the menu entry's text"
    [ "$("$HOME/.local/bin/toypad")" = "toypad runs" ] || fail "the installed program"
    if command -v desktop-file-validate > /dev/null; then desktop-file-validate "$HOME"/.local/share/applications/*.desktop; fi
    "$work/out/uninstall.sh"
    [ "$(find "$HOME" -type f | wc -l)" -eq 0 ] || fail "uninstall.sh left files"
    rm "$from/Toy.Monitor.Desktop" "$from/toyswitch" "$from/toypad"
    bash "$here/package-linux.sh" --from "$from" "${toy[@]:0:2}" --icon-png "$icon" --output "$work/one.tar.gz"
fi
echo "all good"

#!/usr/bin/env bash
#
# SPDX-License-Identifier: MIT
# Copyright (c) 1985-2026 Ronny Hansen
# RetroCore Labs
#
# Makes the Linux download of a Retro program: one .tar.gz with its programs (each ONE self-contained
# file), a menu entry and an icon for each window program, install.sh and uninstall.sh. A .tar.gz,
# because a bare program loses its execute bit when it is downloaded.
#
#   package-linux.sh --from DIR --window SPEC... [--command FILE]... --icon-png FILE
#                    [--categories LIST] --output FILE.tar.gz
#
#   --icon-png     the 256 x 256 icon picture, used for every window program
#   --categories   menu categories, each ending in ; (default: Utility;)
#
# common.sh says what the other arguments are. A menu entry file is named <id>.desktop, as the
# desktop entry rules advise. It is NOT named <product>.desktop: that differs from the window
# program's name <Product>.Desktop only in upper and lower case, and on a disk that ignores case
# (Windows, the usual macOS disk) one would overwrite the other.
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
. "$here/common.sh"

icon_png="" categories="Utility;"
while [ $# -gt 0 ]; do
    case "$1" in
        --from) from="${2:-}"; shift 2 ;;
        --window) add_window "${2:-}"; shift 2 ;;
        --command) add_command "${2:-}"; shift 2 ;;
        --icon-png) icon_png="${2:-}"; shift 2 ;;
        --categories) categories="${2:-}"; shift 2 ;;
        --output) output="${2:-}"; shift 2 ;;
        *) die "unknown argument '$1'" ;;
    esac
done
check_programs
need_value --icon-png "$icon_png"
need_value --categories "$categories"
[ -f "$icon_png" ] || die "icon '$icon_png' does not exist"

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
for name in "${programs[@]}"; do
    case "$name" in *" "*) die "a program's file name may not have a space: '$name'" ;; esac
    cp "$from/$name" "$stage/$name"
    chmod 755 "$stage/$name"
done

ids="" icons=""
for i in "${!window_files[@]}"; do
    # The icon is named after the product: RetroX25 Monitor has retrox25-monitor.png.
    icon=$(printf '%s' "${window_products[$i]}" | tr '[:upper:] ' '[:lower:]-')
    cp "$icon_png" "$stage/$icon.png"
    # StartupWMClass is what the program's windows report (X11 WM_CLASS), so the desktop puts a
    # running window under its menu entry. Avalonia uses the name of the program's assembly, which
    # is the file name, unless the program sets X11PlatformOptions.WmClass.
    fill_template "$here/app.desktop.template" "$stage/${window_ids[$i]}.desktop" \
        "PRODUCT=${window_products[$i]}" "DESCRIPTION=${window_descriptions[$i]}" "WINDOW_FILE=${window_files[$i]}" \
        "LOWER_NAME=$icon" "CATEGORIES=$categories" "WM_CLASS=${window_files[$i]}"
    chmod 644 "$stage/$icon.png" "$stage/${window_ids[$i]}.desktop"
    cat "$stage/${window_ids[$i]}.desktop"
    ids="$ids ${window_ids[$i]}"
    icons="$icons $icon"
done
for script in install.sh uninstall.sh; do
    fill_template "$here/$script.template" "$stage/$script" "PRODUCT=${window_products[0]}" \
        "PROGRAMS=${programs[*]}" "MENU_ENTRIES=${ids# }" "ICONS=${icons# }"
    chmod 755 "$stage/$script"
    # The script must at least be read without an error by the shell that will run it.
    sh -n "$stage/$script"
done

# Count the files and compare the programs with what was published: if two names ever collide on a
# disk that ignores case, one file has silently replaced the other, and this stops instead of
# packing a download with a program missing.
staged=$(find "$stage" -type f | wc -l | tr -d ' ')
wanted=$((${#programs[@]} + 2 * ${#window_files[@]} + 2))
[ "$staged" -eq "$wanted" ] || die "expected $wanted files in the package and have $staged: two of the names are the same on this disk"
for name in "${programs[@]}"; do
    cmp -s "$from/$name" "$stage/$name" || die "'$stage/$name' is not the published program"
done

mkdir -p "$(dirname "$output")"
(cd "$stage" && tar -czf - -- *) > "$output"
tar -tvzf "$output"

#!/usr/bin/env bash
#
# SPDX-License-Identifier: MIT
# Copyright (c) 1985-2026 Ronny Hansen
# RetroCore Labs
#
# Makes the macOS download of a Retro program: one .tar.gz with a bundle folder for each window
# program (macOS takes the name and the icon a person sees from the bundle) and the command-line
# programs beside them. Runs on macOS only: it needs iconutil, plutil and sips.
#
#   <Product>.app/Contents/MacOS/<file>              the window program, ONE self-contained file
#   <Product>.app/Contents/Resources/<Product>.icns  the icon
#   <Product>.app/Contents/Info.plist                name, bundle id, icon, version
#
#   package-macos.sh --from DIR --window SPEC... [--command FILE]... --version VERSION
#                    --min-macos VERSION [--icon-pattern 'PATH-WITH-{size}.png'] [--icon-png FILE]
#                    --output FILE.tar.gz
#
#   --version        the release version, for example 1.2.3 or 1.2.3-rc1. macOS wants digits and
#                    dots only, so the bundle carries the part in front of the first '-'.
#   --min-macos      the oldest macOS the programs start on (what the .NET version supports)
#   --icon-pattern   where icon pictures drawn for each size are, with {size} for the side in pixels:
#                    'Assets/RetroCommander-{size}.png' finds RetroCommander-16.png, -32.png ...
#   --icon-png       one large square picture (best 1024 x 1024); the sizes the pattern does not
#                    give are made from it. One of the two is required.
#
# common.sh says what the other arguments are.
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
. "$here/common.sh"

version="" min_macos="" icon_pattern="" icon_png=""
while [ $# -gt 0 ]; do
    case "$1" in
        --from) from="${2:-}"; shift 2 ;;
        --window) add_window "${2:-}"; shift 2 ;;
        --command) add_command "${2:-}"; shift 2 ;;
        --version) version="${2:-}"; shift 2 ;;
        --min-macos) min_macos="${2:-}"; shift 2 ;;
        --icon-pattern) icon_pattern="${2:-}"; shift 2 ;;
        --icon-png) icon_png="${2:-}"; shift 2 ;;
        --output) output="${2:-}"; shift 2 ;;
        *) die "unknown argument '$1'" ;;
    esac
done
check_programs
need_value --version "$version"
need_value --min-macos "$min_macos"
[ -n "$icon_pattern$icon_png" ] || die "--icon-pattern or --icon-png is required"
case "$icon_pattern" in
    "" | *"{size}"*) ;;
    *) die "--icon-pattern must contain {size}" ;;
esac
[ -z "$icon_png" ] || [ -f "$icon_png" ] || die "icon '$icon_png' does not exist"
for tool in iconutil plutil sips; do
    command -v "$tool" > /dev/null || die "$tool is not on the search path (this script runs on macOS)"
done

# 1.2.3-rc1 -> 1.2.3. CFBundleShortVersionString and CFBundleVersion hold three numbers.
bundle_version="${version%%-*}"
if ! printf '%s' "$bundle_version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
    die "version '$version' does not start with MAJOR.MINOR.PATCH"
fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
stage="$work/stage"
mkdir "$stage"

# The icon. iconutil wants a folder named *.iconset holding pictures with these exact names; the
# @2x ones are the same picture at twice the size. A size there is no picture for is left out and
# said so: macOS then scales the nearest one.
iconset="$work/app.iconset"
mkdir "$iconset"
found=0
for entry in \
    "icon_16x16.png=16" "icon_16x16@2x.png=32" \
    "icon_32x32.png=32" "icon_32x32@2x.png=64" \
    "icon_128x128.png=128" "icon_128x128@2x.png=256" \
    "icon_256x256.png=256" "icon_256x256@2x.png=512" \
    "icon_512x512.png=512" "icon_512x512@2x.png=1024"; do
    name="${entry%%=*}"
    size="${entry#*=}"
    picture="${icon_pattern//\{size\}/$size}"
    if [ -n "$picture" ] && [ -f "$picture" ]; then
        cp "$picture" "$iconset/$name"
    elif [ -n "$icon_png" ] && [ "$(sips -g pixelWidth "$icon_png" | sed -n 's/.*pixelWidth: //p')" -ge "$size" ]; then
        sips -z "$size" "$size" "$icon_png" --out "$iconset/$name" > /dev/null
    else
        echo "icon: no $size x $size picture, $name is left out"
        continue
    fi
    found=$((found + 1))
done
[ "$found" -gt 0 ] || die "no icon picture was found"
iconutil --convert icns --output "$work/app.icns" "$iconset"

for i in "${!window_files[@]}"; do
    product="${window_products[$i]}"
    app="$stage/$product.app"
    mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
    cp "$from/${window_files[$i]}" "$app/Contents/MacOS/${window_files[$i]}"
    chmod 755 "$app/Contents/MacOS/${window_files[$i]}"
    cp "$work/app.icns" "$app/Contents/Resources/$product.icns"
    fill_template "$here/Info.plist.template" "$app/Contents/Info.plist" \
        "PRODUCT=$(xml_text "$product")" "WINDOW_FILE=$(xml_text "${window_files[$i]}")" \
        "BUNDLE_ID=$(xml_text "${window_ids[$i]}")" "ICON_FILE=$(xml_text "$product.icns")" \
        "BUNDLE_VERSION=$bundle_version" "MIN_MACOS=$(xml_text "$min_macos")"
    cat "$app/Contents/Info.plist"
    # A property list macOS cannot read gives a bundle that does not start: stop here instead.
    plutil -lint "$app/Contents/Info.plist"
done
# The bash of macOS (3.2) stops on an empty list under set -u, hence the count first.
if [ "${#command_files[@]}" -gt 0 ]; then
    for name in "${command_files[@]}"; do
        cp "$from/$name" "$stage/$name"
        chmod 755 "$stage/$name"
    done
fi

mkdir -p "$(dirname "$output")"
# COPYFILE_DISABLE: without it the macOS tar adds a hidden ._name file beside every file that has
# extended attributes, and those would show up as stray files where the download is unpacked.
(cd "$stage" && COPYFILE_DISABLE=1 tar -czf - -- *) > "$output"
tar -tvzf "$output"

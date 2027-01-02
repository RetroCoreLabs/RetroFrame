#!/usr/bin/env bash
#
# SPDX-License-Identifier: MIT
# Copyright (c) 1985-2026 Ronny Hansen
# RetroCore Labs
#
# Makes the Windows download of a Retro program: one .zip with its programs, each ONE self-contained
# file. The program's icon and name are inside the .exe already.
#
#   package-windows.sh --from DIR --window SPEC... [--command FILE]... --output FILE.zip
#
# common.sh says what each argument is. Needs zip or 7z (GitHub's Windows machines have 7z).
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
. "$here/common.sh"

while [ $# -gt 0 ]; do
    case "$1" in
        --from) from="${2:-}"; shift 2 ;;
        --window) add_window "${2:-}"; shift 2 ;;
        --command) add_command "${2:-}"; shift 2 ;;
        --output) output="${2:-}"; shift 2 ;;
        *) die "unknown argument '$1'" ;;
    esac
done
check_programs

mkdir -p "$(dirname "$output")"
output_full="$(cd "$(dirname "$output")" && pwd)/$(basename "$output")"
rm -f "$output_full"
if command -v zip > /dev/null; then
    (cd "$from" && zip -9 "$output_full" "${programs[@]}")
elif command -v 7z > /dev/null; then
    (cd "$from" && 7z a -tzip -mx=9 "$output_full" "${programs[@]}")
else
    die "neither zip nor 7z is on the search path"
fi

# Read the .zip back: it must hold the programs and nothing else. The same two tools as above:
# GitHub's Windows machine has 7z and no unzip.
if command -v unzip > /dev/null; then
    listed=$(unzip -Z1 "$output_full" | tr -d '\r' | LC_ALL=C sort)
elif command -v 7z > /dev/null; then
    # -slt prints one "Path = NAME" line for each file; -ba leaves out the heading about the archive.
    listed=$(7z l -ba -slt "$output_full" | tr -d '\r' | sed -n 's/^Path = //p' | LC_ALL=C sort)
else
    die "neither unzip nor 7z is on the search path"
fi
if [ "$listed" != "$(printf '%s\n' "${programs[@]}" | LC_ALL=C sort)" ]; then
    echo "$listed"
    die "$output does not hold exactly the programs"
fi
ls -la "$output_full"

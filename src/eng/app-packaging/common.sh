#
# SPDX-License-Identifier: MIT
# Copyright (c) 1985-2026 Ronny Hansen
# RetroCore Labs
#
# Shared parts of the release packaging scripts (package-windows.sh, package-linux.sh,
# package-macos.sh). Sourced, never run. Nothing in here names a product: every name comes in as
# an argument, so every Retro program uses the same scripts.

# The arguments all three scripts take:
#
#   --from DIR       the folder with the published programs. It must hold exactly the programs named
#                    with --window and --command, each ONE self-contained file, and nothing else.
#   --window SPEC    a window program: 'FILE|PRODUCT|ID|DESCRIPTION'. Give it once for each one.
#                      FILE         the program file: <Product>.Desktop (with .exe on Windows)
#                      PRODUCT      the name people see (menu, Dock), for example RetroX25 Monitor
#                      ID           the program's id in reverse-domain form, for example
#                                   io.github.retrocorelabs.retrox25monitor
#                      DESCRIPTION  one line that says what it is
#   --command FILE   a command-line program. Give it once for each one; there may be none.
#   --output FILE    the download to write

# Stops the script with a message on standard error.
die() {
    echo "error: $*" >&2
    exit 1
}

# need_value NAME VALUE: stops when a required argument was not given.
need_value() {
    [ -n "$2" ] || die "$1 is required"
}

from="" output=""
window_files=() window_products=() window_ids=() window_descriptions=() command_files=() programs=()

# add_window SPEC: takes 'FILE|PRODUCT|ID|DESCRIPTION' apart.
add_window() {
    local file product id description rest
    IFS='|' read -r file product id description rest <<< "$1"
    [ -n "$file" ] && [ -n "$product" ] && [ -n "$id" ] && [ -n "$description" ] && [ -z "$rest" ] \
        || die "--window wants 'FILE|PRODUCT|ID|DESCRIPTION', not '$1'"
    window_files+=("$file")
    window_products+=("$product")
    window_ids+=("$id")
    window_descriptions+=("$description")
    programs+=("$file")
}

# add_command FILE
add_command() {
    need_value --command "$1"
    command_files+=("$1")
    programs+=("$1")
}

# check_programs: the published folder must hold exactly the programs that were named. A Retro
# program ships as ONE file with everything inside it. A loose .dll, .pdb or any other file here
# means a publish switch stopped working: fail rather than ship it.
check_programs() {
    need_value --from "$from"
    need_value --output "$output"
    [ -d "$from" ] || die "the folder '$from' does not exist"
    [ "${#window_files[@]}" -gt 0 ] || die "--window is required at least once"
    ls -la "$from"
    local wanted found doubles
    wanted=$(printf '%s\n' "${programs[@]}" | LC_ALL=C sort)
    found=$(cd "$from" && find . -type f | sed 's|^\./||' | LC_ALL=C sort)
    if [ "$wanted" != "$found" ]; then
        diff <(echo "$wanted") <(echo "$found") || true
        die "'$from' does not hold exactly the programs that were named (< is named, > is there)"
    fi
    # On Windows and the usual macOS disk two names that differ only in upper and lower case are
    # the same file, and one would silently replace the other.
    doubles=$(printf '%s\n' "${programs[@]}" | tr '[:upper:]' '[:lower:]' | sort | uniq -d)
    [ -z "$doubles" ] || die "two programs have the same name when upper and lower case do not count: $doubles"
}

# fill_template TEMPLATE OUTPUT NAME=VALUE...: copies TEMPLATE to OUTPUT with every @NAME@ replaced
# by VALUE. Stops when a @NAME@ is left over, so a template can never ship with a hole in it.
fill_template() {
    local template="$1" output="$2" pair name value script=""
    shift 2
    [ -f "$template" ] || die "template '$template' does not exist"
    for pair in "$@"; do
        name="${pair%%=*}"
        value="${pair#*=}"
        # In a sed replacement \ & and the separator | have a meaning of their own.
        value=$(printf '%s' "$value" | sed -e 's/[\\&|]/\\&/g')
        script="${script}s|@${name}@|${value}|g;"
    done
    # tr: a template checked out on Windows may carry CR line ends, which would break a shell
    # script or a menu entry on the system it is meant for.
    tr -d '\r' < "$template" | sed -e "$script" > "$output"
    if grep -n '@[A-Z_][A-Z_]*@' "$output"; then
        die "$output still has a placeholder that was not filled in"
    fi
}

# xml_text VALUE: VALUE with the three characters XML text cannot hold written as entities.
xml_text() {
    printf '%s' "$1" | sed -e 's/&/\&amp;/g' -e 's/</\&lt;/g' -e 's/>/\&gt;/g'
}

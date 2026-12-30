#!/usr/bin/env bash
# Installs the latest release of Wee Hardware Stat Monitor on Linux for the current user, or updates it. Only uses
# root to let the user read how much power the CPU uses.
#
#   curl -fsSL https://raw.githubusercontent.com/vinodmishra/wee-hardware-stat-monitor/main/install.sh | bash
#
# Add "-s -- --uninstall" at the end to remove it again.
set -euo pipefail

name="Wee Hardware Stat Monitor"
id="WeeHardwareStatMonitor"
url="https://github.com/vinodmishra/wee-hardware-stat-monitor/releases/latest/download/$id-linux-x64.tar.gz"

data="${XDG_DATA_HOME:-$HOME/.local/share}"
app="$data/$id"
menu="$data/applications/$id.desktop"
icon="$data/icons/hicolor/scalable/apps/$id.svg"
autostart="${XDG_CONFIG_HOME:-$HOME/.config}/autostart/$id.desktop"
power_rule="/etc/udev/rules.d/70-$id.rules"

fail() {
    echo "$1" >&2
    exit 1
}

# Replacing the files of a running app can crash it, and it may be flashing a display
check_not_running() {
    local process
    for process in /proc/[0-9]*; do
        if [ "$process/exe" -ef "$app/$id" ]; then
            fail "$name is running. Exit it with its icon next to the clock, then run this again."
        fi
    done
}

# Prints the file that counts the energy the CPU uses. It's called intel on AMD processors too.
find_cpu_energy() {
    local zone
    for zone in /sys/class/powercap/intel-rapl:*; do
        case "$(cat "$zone/name" 2> /dev/null)" in
            package-0*) echo "$zone/energy_uj"; return ;;
        esac
    done
    return 1
}

# Since 2020 only root can read it, as exact values can help other programs to guess secrets. So this is only for the
# current user, and udev does it again after every start.
allow_cpu_power() {
    local energy
    energy="$(find_cpu_energy)" || return 0
    [ ! -r "$energy" ] || return 0

    echo "Letting your account read how much power the CPU uses, which needs sudo"
    # shellcheck disable=SC2016 # $1 and $2 are for the other shell
    if ! sudo sh -c 'umask 022 && echo "$1" > "$2" && udevadm control --reload && udevadm trigger --subsystem-match=powercap && udevadm settle --timeout=10' sh \
        "ACTION!=\"remove\", SUBSYSTEM==\"powercap\", KERNEL==\"intel-rapl:*\", ATTR{name}==\"package-0*\", RUN+=\"/bin/chown $(id -u) /sys%p/energy_uj\"" \
        "$power_rule" || [ ! -r "$energy" ]; then
        echo "That didn't work, so the app can't show the power of the CPU. Run this again to retry." >&2
    fi
}

# Leaves the rule alone if it's for another user of this PC
forbid_cpu_power() {
    grep -qs "/bin/chown $(id -u) " "$power_rule" || return 0
    echo "Removing the right to read the power of the CPU, which needs sudo"
    # shellcheck disable=SC2016 # $1 and $2 are for the other shell
    sudo sh -c 'rm -f "$1" && udevadm control --reload && { [ -z "$2" ] || chown root "$2"; }' sh "$power_rule" "$(find_cpu_energy || true)" ||
        echo "That didn't work. Delete $power_rule yourself to do it." >&2
}

uninstall() {
    check_not_running
    # The compilers that the app downloaded are in WeeStats
    rm -rf "$app" "$data/WeeStats"
    rm -f "$menu" "$icon" "$autostart"
    forbid_cpu_power
    echo "$name is removed. Your settings are still in ${XDG_CONFIG_HOME:-$HOME/.config}/$id."
}

install_app() {
    [ "$(uname -s)" = "Linux" ] || fail "This script is for Linux. There is an installer for Windows."
    [ "$(uname -m)" = "x86_64" ] || fail "There is only a version for 64-bit x86 processors, and this is $(uname -m)."
    check_not_running

    # Next to the final folder, so it can take its place in one go. Not local, as it's still needed when the script ends.
    mkdir -p "$data"
    new="$(mktemp -d "$data/$id.XXXXXX")"
    trap 'rm -rf "$new"' EXIT

    echo "Downloading $name"
    curl -fL --progress-bar "$url" -o "$new/download.tar.gz" || fail "The download failed. Try it again later."
    mkdir "$new/app"
    tar -xzf "$new/download.tar.gz" -C "$new/app" || fail "The download is damaged. Try it again."
    [ -x "$new/app/$id" ] || fail "The download doesn't have the app in it."

    rm -rf "$app"
    mv "$new/app" "$app"

    mkdir -p "$(dirname "$menu")" "$(dirname "$icon")"
    cp "$app/logo.svg" "$icon"
    cat > "$menu" <<END
[Desktop Entry]
Type=Application
Name=$name
Comment=Shows the temperatures, loads and fan speeds of your PC on a small display
Exec="$app/$id"
Icon=$id
Terminal=false
Categories=System;Monitor;
StartupWMClass=$id
END

    allow_cpu_power
    echo "$name is installed. Start it from the menu of your desktop."
    if ! command -v sensors > /dev/null; then
        echo "For temperatures and fans, also install the package lm-sensors, which is called lm_sensors on Fedora and Arch."
    fi
}

# In a function, so nothing runs if only a part of this script arrives
main() {
    case "${1:-}" in
        "") install_app ;;
        --uninstall) uninstall ;;
        *) fail "Unknown option $1. There is only --uninstall." ;;
    esac
}

main "$@"

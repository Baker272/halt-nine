#!/bin/bash
# Tests the built Mac app: it plays one day by itself with a touch screen of its own, and then it
# kills itself at every moment of a day and has to come back to the same spot.
#
#   HALT_SELF_PLAY=1 HALT_PLAY_LOG=1 tools/mac/build_mac.sh
#   tools/mac/self_play.sh <folder for the results> [day|kills|kill <moment>]
#
# It uses saves of its own, makes no sound and starts and ends only its own copy of the app.
set -uo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
app="$root/builds/halt-nine-self-play.app/Contents/MacOS"
program="$(ls -d "$app"/* 2>/dev/null | head -1)"
if [[ -z "$program" ]]; then
    echo "There is no self-play build. The first lines of this script say how to make one."
    exit 1
fi

mkdir -p "$1"
out="$(cd "$1" && pwd)"
what="${2:-all}"
window=(-screen-fullscreen 0 -screen-width 1280 -screen-height 800)
failed=0

play_day() {
    rm -rf "$out/day"
    mkdir -p "$out/day"
    "$program" "${window[@]}" -halt-folder "$out/day" -halt-pictures yes -logFile "$out/day/log.txt" > /dev/null 2>&1
    local code=$?
    cat "$out/day/day.txt" 2>/dev/null || echo "The day did not end."
    [[ $code -eq 0 ]] || failed=1

    # The Editor has every shader. A build can lose one without any error, and then it only looks worse.
    if grep "has been stripped from the build" "$out/day/log.txt"; then
        failed=1
    fi
}

kill_at() {
    local folder="$out/kills/$1"
    rm -rf "$folder"
    mkdir -p "$folder"
    "$program" "${window[@]}" -halt-folder "$folder" -halt-kill-at "$1" -logFile "$folder/first.txt" > /dev/null 2>&1
    local code=$?
    "$program" "${window[@]}" -halt-folder "$folder" -halt-note "$folder/after.txt" -logFile "$folder/second.txt" > /dev/null 2>&1
    if [[ $code -eq 137 ]] && cmp -s "$folder/before.txt" "$folder/after.txt" && ! grep -q "Exception" "$folder/second.txt"; then
        echo "same     $1"
    else
        echo "DIFFERS  $1 (ended with $code)"
        diff "$folder/before.txt" "$folder/after.txt"
        failed=1
    fi
}

moments() {
    grep -oE 'yield return \("[a-z-]+"' "$root/unity/HaltNine/Assets/Game/Booth/SelfPlay.cs" | cut -d'"' -f2 | sed '/^stamp-$/d'
    printf 'stamp-%s-in-hand\n' pass refuse detain settle seal
}

[[ "$what" == "all" || "$what" == "day" ]] && play_day
if [[ "$what" == "kill" ]]; then
    kill_at "$3"
elif [[ "$what" == "all" || "$what" == "kills" ]]; then
    while read -r moment; do kill_at "$moment"; done < <(moments)
fi

exit $failed

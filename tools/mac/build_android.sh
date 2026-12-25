#!/bin/bash
# Builds a signed APK into /builds. Needs the key from make_signing_key.sh.
# For a build on our own phones that writes frame times to play.txt, run it with HALT_PLAY_LOG=1.
# HALT_DEBUG=1 adds the debug menu. Never for a build that other people get.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
export HALT_KEYSTORE_PATH="$HOME/.halt-nine-signing/halt-nine.keystore"
export HALT_PLAY_LOG="${HALT_PLAY_LOG:-0}"
if [[ "$HALT_PLAY_LOG" == "1" ]]; then
    echo "This build writes play.txt."
else
    echo "This build does not write play.txt."
fi
export HALT_DEBUG="${HALT_DEBUG:-0}"
if [[ "$HALT_DEBUG" == "1" ]]; then
    echo "This build has the debug menu."
else
    echo "This build has no debug menu."
fi
export HALT_KEY_ALIAS="halt-nine"
if [[ ! -f "$HALT_KEYSTORE_PATH" ]]; then
    echo "There is no signing key yet. The owner runs tools/mac/make_signing_key.sh once."
    exit 1
fi
HALT_KEYSTORE_PASSWORD="$(security find-generic-password -a halt-nine -s halt-nine-signing -w)"
export HALT_KEYSTORE_PASSWORD

unity run "$root/unity/HaltNine" -- -buildTarget Android -executeMethod HaltNine.Editor.Builder.BuildAndroid

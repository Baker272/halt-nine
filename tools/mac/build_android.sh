#!/bin/bash
# Builds a signed APK into /builds. Needs the key from make_signing_key.sh.
# These builds are for our own phones, so they write frame times to play.txt in the app's folder.
# For a release, run it with HALT_PLAY_LOG=0.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
export HALT_KEYSTORE_PATH="$HOME/.halt-nine-signing/halt-nine.keystore"
export HALT_PLAY_LOG="${HALT_PLAY_LOG:-1}"
export HALT_KEY_ALIAS="halt-nine"
if [[ ! -f "$HALT_KEYSTORE_PATH" ]]; then
    echo "There is no signing key yet. The owner runs tools/mac/make_signing_key.sh once."
    exit 1
fi
HALT_KEYSTORE_PASSWORD="$(security find-generic-password -a halt-nine -s halt-nine-signing -w)"
export HALT_KEYSTORE_PASSWORD

unity run "$root/unity/HaltNine" -- -buildTarget Android -executeMethod HaltNine.Editor.Builder.BuildAndroid

#!/bin/bash
# Builds a signed APK into /builds. Needs the key from make_signing_key.sh.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
export HALT_KEYSTORE_PATH="$HOME/.halt-nine-signing/halt-nine.keystore"
export HALT_KEY_ALIAS="halt-nine"
if [[ ! -f "$HALT_KEYSTORE_PATH" ]]; then
    echo "There is no signing key yet. The owner runs tools/mac/make_signing_key.sh once."
    exit 1
fi
HALT_KEYSTORE_PASSWORD="$(security find-generic-password -a halt-nine -s halt-nine-signing -w)"
export HALT_KEYSTORE_PASSWORD

unity run "$root/unity/HaltNine" -- -buildTarget Android -executeMethod HaltNine.Editor.Builder.BuildAndroid

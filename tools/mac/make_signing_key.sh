#!/bin/bash
# Makes the one key that signs every Android build. The owner runs this once, in their own
# terminal. The key goes in a private folder and its password in the Mac's keychain, so
# neither is ever in the repository, a log or a chat.
set -euo pipefail

folder="$HOME/.halt-nine-signing"
key="$folder/halt-nine.keystore"
service="halt-nine-signing"
keytool="/Applications/Unity/Hub/Editor/6000.7.1f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool"

if [[ -e "$key" ]]; then
    echo "There is already a key at $key. Nothing was changed."
    exit 1
fi

read -r -s -p "Choose a password (at least 12 characters): " password; echo
read -r -s -p "Type it again: " again; echo
if [[ "$password" != "$again" || ${#password} -lt 12 ]]; then
    echo "The passwords differ or are too short. Nothing was made."
    exit 1
fi

mkdir -p "$folder"
chmod 700 "$folder"
HALT_KEYSTORE_PASSWORD="$password" "$keytool" -genkeypair -keystore "$key" -alias halt-nine \
    -storetype PKCS12 -keyalg RSA -keysize 4096 -validity 12000 \
    -dname "CN=Halt Nine" -storepass:env HALT_KEYSTORE_PASSWORD
chmod 600 "$key"

echo "The keychain will ask for the same password once more, so that builds can use it."
security add-generic-password -U -a halt-nine -s "$service" -w

echo
echo "Done. Now back up both of these somewhere safe. Without them, updates cannot install over old builds:"
echo "  1. the file $key"
echo "  2. the password"

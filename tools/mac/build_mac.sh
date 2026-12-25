#!/bin/bash
# Builds the Mac app into /builds. HALT_DEBUG=1 adds the debug menu.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
unity run "$root/unity/HaltNine" -- -buildTarget StandaloneOSX -executeMethod HaltNine.Editor.Builder.BuildMac

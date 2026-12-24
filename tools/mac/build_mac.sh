#!/bin/bash
# Builds the Mac app into /builds.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
unity run "$root/unity/HaltNine" -- -buildTarget StandaloneOSX -executeMethod HaltNine.Editor.Builder.BuildMac

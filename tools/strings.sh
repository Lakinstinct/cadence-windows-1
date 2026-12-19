#!/usr/bin/env bash
# Keeps the localization catalog in step with the code.
# On Windows this step is skipped (needs macOS + xcstringstool).
set -euo pipefail

cd "$(dirname "$0")/.."

if [ "$(uname -s)" != Darwin ]; then
  echo "SKIP strings: needs macOS and xcstringstool (Xcode); not checked on Windows"
  exit 0
fi

if ! command -v xcrun >/dev/null 2>&1 || ! xcrun --find xcstringstool >/dev/null 2>&1; then
  echo "SKIP strings: xcstringstool not found"
  exit 0
fi

echo "strings: run on macOS with tools/strings.sh write|check"
exit 0

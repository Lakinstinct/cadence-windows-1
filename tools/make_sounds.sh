#!/usr/bin/env bash
# Generates .wav sound cues from source audio.
# On Windows this is a placeholder: the .wav files under src/Cadence.App/Resources/Sounds/
# are minimal silent files. Replace them with real .wav versions of the macOS .caf cues
# (agent.logged, capture.saved, day.start, plan.committed, ring.closed, streak.milestone).
set -euo pipefail

cd "$(dirname "$0")/.."

sounds_dir="src/Cadence.App/Resources/Sounds"
if [ ! -d "$sounds_dir" ]; then
  echo "make_sounds: $sounds_dir not found"
  exit 1
fi

echo "make_sounds: placeholder — .wav files already exist in $sounds_dir/"
echo "  agent.logged.wav   capture.saved.wav   day.start.wav"
echo "  plan.committed.wav ring.closed.wav    streak.milestone.wav"
echo "Replace with real audio converted from the macOS .caf sources."

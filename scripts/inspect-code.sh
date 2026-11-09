#!/usr/bin/env bash
# JetBrains code inspection (the Rider engine) at SUGGESTION level; exits 1 when anything is reported.
# Needs the global tool: dotnet tool install -g JetBrains.ReSharper.GlobalTools
set -euo pipefail
cd "$(dirname "$0")/.."

if ! command -v jb >/dev/null; then
  echo "jb not found: dotnet tool install -g JetBrains.ReSharper.GlobalTools" >&2
  exit 1
fi

report="$(mktemp)"
trap 'rm -f "$report"' EXIT

jb inspectcode K.Fixer.slnx "$@" --format=Text --severity=SUGGESTION --output="$report" >/dev/null

# The text report lists issues under file headers; any indented line is an issue.
if grep -q '^ ' "$report"; then
  cat "$report"
  exit 1
fi

echo "Code inspection: no issues."

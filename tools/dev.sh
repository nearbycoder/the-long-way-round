#!/bin/bash
# Quick Linux development player from the main project:  tools/dev.sh        then: tools/play.sh "new; wait 3; shot a; quit" [folder]
R="$(cd "$(dirname "$0")/.." && pwd)"; KIT_OUT="$R/build/out" KIT_BUILD=Dev LOG="$R/build/logs/Dev.log" "$R/tools/unity.sh" Kit.EditorTools.Build.With -buildTarget Linux64 2>&1

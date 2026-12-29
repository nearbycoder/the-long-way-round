#!/bin/bash
# The balance bot and the tests of the rules, headless. tools/bot/run.sh [test|play|tune|bench]
D="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk/dotnet"; command -v "$D" >/dev/null || D=dotnet
cd "$(dirname "$0")" && export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 && "$D" build bot.csproj -c Release -v q --nologo 2>&1 | grep -E "error" | sort -u; exec "$D" ../../build/core/bin/bot.dll "$@"

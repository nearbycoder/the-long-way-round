#!/bin/bash
# Compiles every script in seconds without opening the editor (uses the assemblies of the last import): tools/check/check.sh
R="$(cd "$(dirname "$0")/../.." && pwd)"; U="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data"; W="/dev/shm/tlwr-check/${1:-main}"; mkdir -p "$W"
A="$R/unity/Library/ScriptAssemblies"
{ echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><LangVersion>9.0</LangVersion><Nullable>disable</Nullable><EnableDefaultCompileItems>false</EnableDefaultCompileItems><AllowUnsafeBlocks>true</AllowUnsafeBlocks><NoWarn>0169;0649;0414;1701;1702;0108;0618;3021;8632</NoWarn><DefineConstants>UNITY_7000_0_OR_NEWER;ENABLE_INPUT_SYSTEM;UNITY_EDITOR;UNITY_STANDALONE_LINUX;UNITY_STANDALONE</DefineConstants><DisableImplicitNamespaceImports>true</DisableImplicitNamespaceImports></PropertyGroup><ItemGroup>'
echo "<Compile Include=\"$R/unity/Assets/Scripts/**/*.cs\" />"; echo "<Compile Include=\"$R/unity/Assets/Editor/**/*.cs\" /><Compile Include=\"$R/unity/Assets/Kit/**/*.cs\" />"
for f in "$U"/Managed/UnityEngine/*.dll; do echo "<Reference Include=\"$(basename "$f" .dll)\"><HintPath>$f</HintPath><Private>false</Private></Reference>"; done
for f in "$A"/*.dll; do b=$(basename "$f" .dll); case "$b" in Assembly-CSharp*|LongWay*|*Tests*) ;; *) echo "<Reference Include=\"$b\"><HintPath>$f</HintPath><Private>false</Private></Reference>";; esac; done
echo '</ItemGroup></Project>'; } > "$W/check.csproj"
cd "$W" && DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 "$U/DotNetSdk/dotnet" build check.csproj -v q --nologo 2>&1 | grep -E "error|Build succeeded|Warn.*0" | sed "s#$R/##g; s# \[.*csproj\]##" | sort -u | head -${MAX:-40}

#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
engine="$(command -v "${1:-godot}")"
packages="$(dirname "$(readlink -f "$engine")")/GodotSharp/Tools/nupkgs"
if [ ! -f "$packages/Godot.NET.Sdk.4.5.1.nupkg" ]; then
    echo "Pass the path to Godot 4.5.1 .NET as the first argument." >&2
    exit 1
fi
mkdir -p .godot/offline
cp "$packages"/*.nupkg .godot/offline/
export DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet build

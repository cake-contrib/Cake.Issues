#!/bin/bash
set -e
cd "$(dirname "$0")"

dotnet tool restore

locked_mode=false
if [[ -n "${CI:-}${TF_BUILD:-}${APPVEYOR:-}" ]]; then
    locked_mode=true
fi
exec dotnet run --project build/Build.csproj "-p:RestoreLockedMode=$locked_mode" -- "$@"
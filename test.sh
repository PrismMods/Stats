#!/bin/bash
# Offline tests (Stats.Tests). Ends with ALL PASS; exit 1 on any failure.
set -euo pipefail
cd "$(dirname "$0")"
dotnet run --project Stats.Tests/Stats.Tests.csproj -c Release

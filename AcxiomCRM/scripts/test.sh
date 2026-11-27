#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_USE_POLLING_FILE_WATCHER=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
"${DOTNET_BIN:-dotnet}" test AcxiomCRM.sln --configuration Release --logger "trx;LogFileName=acceptance.trx" --results-directory TestResults

#!/usr/bin/env bash
set -euo pipefail
CRM_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
CRM_DOTNET="${DOTNET_BIN:-dotnet}"
if ! command -v "$CRM_DOTNET" >/dev/null 2>&1; then
  echo "Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0, then run this script again." >&2
  exit 1
fi
export DOTNET_USE_POLLING_FILE_WATCHER=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export ASPNETCORE_ENVIRONMENT=Development
if [ -z "${Seed__DemoPassword:-}" ]; then
  read -r -s -p "Choose the demo account password (10+ characters, uppercase, lowercase, number, symbol): " Seed__DemoPassword
  printf '\n'
  export Seed__DemoPassword
fi
printf '%s\n' "Opening AcxiomCRM at http://localhost:5180" "Demo accounts: admin@acxiomcrm.local, manager@acxiomcrm.local, sales@acxiomcrm.local" "Use the password you chose on the FIRST successful run. Existing account passwords are preserved."
cd "$CRM_ROOT"
exec "$CRM_DOTNET" run --project src/AcxiomCRM --no-launch-profile --urls http://localhost:5180

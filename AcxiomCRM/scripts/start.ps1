$ErrorActionPreference = "Stop"
$CrmRoot = Split-Path $PSScriptRoot -Parent
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0" }
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DOTNET_USE_POLLING_FILE_WATCHER = "1"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
if (-not $env:Seed__DemoPassword) {
    $secure = Read-Host "Choose demo password (10+ characters; upper/lower/number/symbol)" -AsSecureString
    $env:Seed__DemoPassword = [System.Net.NetworkCredential]::new("", $secure).Password
}
Write-Host "Open http://localhost:5180; accounts: admin@acxiomcrm.local, manager@acxiomcrm.local, sales@acxiomcrm.local"
Write-Host "Use the password from the FIRST successful run. Existing passwords are preserved."
Push-Location $CrmRoot
try { dotnet run --project src/AcxiomCRM --no-launch-profile --urls http://localhost:5180 }
finally { Pop-Location; Remove-Item Env:Seed__DemoPassword -ErrorAction SilentlyContinue }

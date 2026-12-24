<#
.SYNOPSIS
    Starts AutoElite for development: PostgreSQL in Docker, then the API and the website, each in a window of its own.

.DESCRIPTION
    Run scripts/Initialize-DevEnvironment.ps1 once first. The API answers at http://localhost:5080 (its reference at
    /scalar) and the website at http://localhost:5173. Close a window to stop its part; PostgreSQL in Docker keeps
    running until `docker compose -f compose.dev.yaml down`, and keeps its data until the same command with -v.

    The API and the website are built here first, one time, and then started without a build: two builds at once, or a
    build while the API runs, fail on Windows, which does not let the files of a running program be replaced. The script
    ends when the API answers. The API answers once its database is ready, which takes minutes the first time, while it
    creates the demo data, and longer with a database on another machine.

.PARAMETER ExistingDatabase
    Uses the PostgreSQL server that the user secrets name, which already runs, and starts nothing in Docker.

.EXAMPLE
    .\scripts\Start-DevEnvironment.ps1

.EXAMPLE
    .\scripts\Start-DevEnvironment.ps1 -ExistingDatabase
#>
[CmdletBinding()]
param(
    [switch] $ExistingDatabase
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$parts = 'AutoElite.API', 'AutoElite.Web'

function Test-Answer([string] $address) {
    try {
        $null = Invoke-WebRequest -Uri $address -UseBasicParsing -TimeoutSec 5
        return $true
    }
    catch {
        return $false
    }
}

$running = Get-Process -Name $parts -ErrorAction SilentlyContinue | Select-Object -ExpandProperty ProcessName -Unique
if ($running) {
    throw "Already running: $($running -join ', '). Close their windows, or stop them in Visual Studio, and start the script again."
}

if (-not $ExistingDatabase) {
    if (-not (Test-Path (Join-Path $repository '.env'))) {
        throw 'Run scripts/Initialize-DevEnvironment.ps1 first, or use a PostgreSQL server that runs with -ExistingDatabase.'
    }

    docker compose -f (Join-Path $repository 'compose.dev.yaml') up -d --wait
    if ($LASTEXITCODE -ne 0) {
        throw 'PostgreSQL did not start: is Docker running on this machine? Or use a server that runs with -ExistingDatabase.'
    }
}

# The website is built from the contract of the API, so its build builds the API too.
Write-Host 'Building the API and the website...'
dotnet build (Join-Path $repository 'src/AutoElite.Web') --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw 'The build failed; the errors are above.' }

$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }
foreach ($part in $parts) {
    Start-Process $shell -WorkingDirectory $repository -ArgumentList '-NoExit', '-Command', "dotnet run --no-build --project src/$part"
}

Write-Host 'Waiting for the API and its database; the first time it also creates the demo data, which takes minutes.'
$launched = Get-Date
while (-not (Test-Answer 'http://localhost:5080/health/live')) {
    # The window needs a moment to start the API; after that, an API that does not run has failed.
    $isRunning = [bool] (Get-Process -Name 'AutoElite.API' -ErrorAction SilentlyContinue)
    if (-not $isRunning -and (Get-Date) - $launched -gt [TimeSpan]::FromSeconds(20)) {
        throw 'The API has stopped; its window says why.'
    }

    Start-Sleep -Seconds 2
}

Write-Host 'Ready: the API is at http://localhost:5080/scalar and the website at http://localhost:5173.'
Write-Host 'The demo users are in the README (Demo data).'

<#
.SYNOPSIS
    Generates an EF Core migration inside a .NET 10 SDK container and copies it back to the repository.

.DESCRIPTION
    dotnet-ef runs in Docker because Windows Smart App Control may block locally built assemblies
    (see DECISIONS.md). Only the Migrations folder of the Infrastructure project is copied back.

.EXAMPLE
    ./scripts/add-migration.ps1 -Name InitialCatalog
#>
param(
    [Parameter(Mandatory = $true)][string]$Name
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $repoRoot "src\backend"
$migrations = Join-Path $backend "src\Siesa.Business.Infrastructure\Persistence\Migrations"
New-Item -ItemType Directory -Force -Path $migrations | Out-Null

$script = @"
set -e
mkdir -p /work
cd /src && tar --exclude=bin --exclude=obj -cf - . | tar -xf - -C /work
cd /work
dotnet build src/Siesa.Business.Api -v q -nologo
dotnet tool install -g dotnet-ef --version 10.0.15 >/dev/null 2>&1 || true
/root/.dotnet/tools/dotnet-ef migrations add $Name --project src/Siesa.Business.Infrastructure --startup-project src/Siesa.Business.Api --output-dir Persistence/Migrations
rm -rf /out/*
cp -r src/Siesa.Business.Infrastructure/Persistence/Migrations/. /out/
"@

docker run --rm `
    -v "${backend}:/src:ro" `
    -v "${migrations}:/out" `
    -v siesa-nuget:/root/.nuget/packages `
    mcr.microsoft.com/dotnet/sdk:10.0 sh -c $script

if ($LASTEXITCODE -ne 0) { throw "Migration generation failed (exit code $LASTEXITCODE)." }
Write-Host "Migration '$Name' written to $migrations"

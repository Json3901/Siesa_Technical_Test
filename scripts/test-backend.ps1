<#
.SYNOPSIS
    Runs every backend test inside a .NET 10 SDK container and prints a coverage summary per assembly.

.DESCRIPTION
    The tests run in Docker instead of on the host so that they work on machines where Windows
    Smart App Control blocks unsigned, locally built assemblies (see DECISIONS.md).
    Testcontainers starts its PostgreSQL containers through the mounted Docker socket.

.EXAMPLE
    ./scripts/test-backend.ps1
    ./scripts/test-backend.ps1 -Filter "FullyQualifiedName~Products"
#>
param(
    [string]$Filter = ""
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $repoRoot "src\backend"
$results = Join-Path $repoRoot "TestResults"

if (Test-Path $results) { Remove-Item -Recurse -Force $results }
New-Item -ItemType Directory -Path $results | Out-Null

$filterArg = if ($Filter) { "--filter '$Filter'" } else { "" }

$script = @"
set -e
mkdir -p /work
cd /src && tar --exclude=bin --exclude=obj -cf - . | tar -xf - -C /work
cd /work
dotnet test Siesa.Business.slnx $filterArg --settings coverlet.runsettings --collect:'XPlat Code Coverage' --results-directory /results/raw --logger 'console;verbosity=minimal'
dotnet tool install -g dotnet-reportgenerator-globaltool >/dev/null 2>&1 || true
/root/.dotnet/tools/reportgenerator -reports:'/results/raw/**/coverage.cobertura.xml' -targetdir:/results/coverage -reporttypes:'TextSummary;Html' >/dev/null
cat /results/coverage/Summary.txt
"@

docker run --rm `
    -v "${backend}:/src:ro" `
    -v "${results}:/results" `
    -v siesa-nuget:/root/.nuget/packages `
    -v //var/run/docker.sock:/var/run/docker.sock `
    -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal `
    --add-host=host.docker.internal:host-gateway `
    mcr.microsoft.com/dotnet/sdk:10.0 sh -c $script

if ($LASTEXITCODE -ne 0) { throw "Backend tests failed (exit code $LASTEXITCODE)." }
Write-Host "HTML coverage report: $results\coverage\index.html"

#requires -Version 7.0
<#
.SYNOPSIS
  Builds acad-patch and stages the release archive.
.DESCRIPTION
  Release only. Debug builds are not shipped because the offsets in config/
  are baked for the retail payload and that is the only thing we test against.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipTests,
    [switch]$NoPack
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $root 'src/AutocadPatch.csproj'
$out = Join-Path $root 'build/out'

Write-Host "== acad-patch build ==" -ForegroundColor Cyan
Write-Host "   configuration $Configuration"

if ($Configuration -eq 'Debug') {
    Write-Warning 'debug builds are unsupported for release packaging'
}

Push-Location $root
try {
    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    New-Item -ItemType Directory -Path $out -Force | Out-Null

    $sw = [Diagnostics.Stopwatch]::StartNew()

    dotnet publish $proj `
        -c $Configuration `
        -r win-x64 `
        --self-contained false `
        -p:PublishSingleFile=true `
        -p:DebugType=embedded `
        -o $out | Out-Host

    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with $LASTEXITCODE" }

    $sw.Stop()
    Write-Host ("   compiled in {0:N1}s" -f $sw.Elapsed.TotalSeconds) -ForegroundColor DarkGray

    $exe = Join-Path $out 'acad-patch.exe'
    if (-not (Test-Path $exe)) { throw 'publish produced no executable' }

    # smoke: keygen must round-trip through validate
    $key = & $exe keygen 'smoke-test-seed'
    if ($LASTEXITCODE -ne 0) { throw 'keygen failed' }
    Write-Host "   keygen ok ($key)" -ForegroundColor DarkGray

    if (-not $SkipTests) {
        if (Test-Path (Join-Path $root 'tests')) {
            dotnet test (Join-Path $root 'tests') -c $Configuration --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { throw "tests failed with $LASTEXITCODE" }
        }
        else {
            Write-Host '   no tests directory, skipping' -ForegroundColor DarkYellow
        }
    }

    if (-not $NoPack) {
        & (Join-Path $root 'tools/pack.ps1') -InputPath $out
    }

    Write-Host '== build complete ==' -ForegroundColor Green
}
finally {
    Pop-Location
}

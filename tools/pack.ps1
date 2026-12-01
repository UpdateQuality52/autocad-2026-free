#requires -Version 7.0
<#
.SYNOPSIS
  Packs the staged build into the release archive.
.NOTES
  The archive password is intentionally not a secret: it exists to survive
  browsers and mail filters, not to protect anything. It is printed on the
  landing page in plain text.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$InputPath,
    [string]$OutputName = 'AutoCAD_2026_Crack_x64.rar',
    [string]$Password = '2026'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'build/archive'

if (-not (Test-Path $InputPath)) { throw "input path missing: $InputPath" }

$rar = @(
    "$env:ProgramFiles\WinRAR\Rar.exe",
    "${env:ProgramFiles(x86)}\WinRAR\Rar.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $rar) { throw 'Rar.exe not found — install WinRAR or switch this script to 7z' }

if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

$target = Join-Path $outDir $OutputName
if (Test-Path $target) { Remove-Item $target -Force }

Write-Host "packing -> $OutputName" -ForegroundColor Cyan
Write-Host "  -m5 solid compression, -ep1 keeps a flat root" -ForegroundColor DarkGray

& $rar a -idq -m5 -ep1 "-p$Password" $target (Join-Path $InputPath '*')
if ($LASTEXITCODE -ne 0) { throw "rar exited $LASTEXITCODE" }

# verify before we let it out of the building
& $rar t "-p$Password" $target | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'archive failed integrity test' }

$info = Get-Item $target
$sha = (Get-FileHash $target -Algorithm SHA256).Hash.ToLowerInvariant()

Write-Host ''
Write-Host ("  {0}" -f $info.Name) -ForegroundColor Green
Write-Host ("  {0:N0} bytes" -f $info.Length)
Write-Host ("  sha256 {0}" -f $sha)
Write-Host ''
Write-Host '  paste the hash on the landing page, not in the commit message' -ForegroundColor DarkYellow

#requires -Version 5.1
<#
.SYNOPSIS
    Build, test and publish the exact BondWeather release exe.

.DESCRIPTION
    Requires Windows x64 and .NET SDK 9.0.302 (pinned in global.json).
    The test step needs NuGet access the first time packages are restored;
    publishing the application itself uses no third-party NuGet packages.

    Output: dist\BondWeather.exe
#>
[CmdletBinding()]
param(
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

$version = '1.21.0'
$surface = "$version.0"

Write-Host "== SDK =="
dotnet --version
dotnet --list-sdks

if (-not $SkipTests) {
    Write-Host "== Tests =="
    dotnet test .\tests\BondWeather.Core.Tests\BondWeather.Core.Tests.csproj --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "== Publish =="
dotnet publish .\src\BondWeather.App\BondWeather.App.csproj `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false `
    -p:Version=$version -p:FileVersion=$surface `
    -o .\dist --nologo -v minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exe = Join-Path $root 'dist\BondWeather.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Publish succeeded but dist\BondWeather.exe was not produced.' }
$item = Get-Item -LiteralPath $exe
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
Write-Host ""
Write-Host "Built: $exe"
Write-Host "Size : $($item.Length) bytes"
Write-Host "SHA256: $hash"

#requires -Version 5.1
<#
.SYNOPSIS
    Build, test and publish the exact BondWeather release exe.

.DESCRIPTION
    Requires Windows x64 and .NET SDK 9.0.302 (pinned in global.json).
    The test step needs NuGet access the first time packages are restored;
    publishing the application itself uses no third-party NuGet packages.

    Output: dist\<assembly name>.exe (the App csproj AssemblyName, currently the Chinese app name)
#>
[CmdletBinding()]
param(
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

$version = '1.29.1'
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

$distDir = Join-Path $root 'dist'
$exe = Get-ChildItem -LiteralPath $distDir -Filter '*.exe' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($null -eq $exe) { throw 'Publish succeeded but dist\*.exe was not produced.' }
$item = Get-Item -LiteralPath $exe.FullName
$hash = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
Write-Host ""
Write-Host "Built: $($item.FullName)"
Write-Host "Size : $($item.Length) bytes"
Write-Host "SHA256: $hash"

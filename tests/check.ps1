# WinForms and manifest smoke tests. No viewer, SDK, or network required.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$src=Join-Path $root 'src'
$out=Join-Path $root 'build\checks'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe=Join-Path $out 'PanelChecks.exe'
& $csc /nologo /target:exe /define:TEST /codepage:65001 /r:System.Web.Extensions.dll "/win32icon:$root\assets\touchlens.ico" "/out:$exe" "$src\Shared.cs" "$src\Setup.cs" "$src\Panel.cs" "$PSScriptRoot\PanelChecks.cs"
if($LASTEXITCODE){throw 'Panel test compilation failed.'}
& $exe
if($LASTEXITCODE){throw 'Panel tests failed.'}

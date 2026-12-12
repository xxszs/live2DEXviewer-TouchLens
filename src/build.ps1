param([string]$Viewer='C:\Program Files (x86)\Steam\steamapps\common\Live2DViewerEX', [switch]$CompileTests)
$ErrorActionPreference='Stop'
$managed=Join-Path $Viewer 'bin\lw\lw_Data\Managed'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if((Get-FileHash "$managed\Assembly-CSharp.dll").Hash -ne 'D5EBBEC9B7E14D8D408FE092D5E4B5C58876AB910A148D9C315828EF51A508CB'){throw 'Unsupported viewer build. Expected the tested 2026.11.20 Steam build.'}
$refs=@('mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.UI','UnityEngine.PhysicsModule','UnityEngine.IMGUIModule','UnityEngine.AnimationModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule','Live2D.Cubism','Newtonsoft.Json') | ForEach-Object {"/r:$managed\$_.dll"}
$dest=Join-Path (Split-Path $PSScriptRoot -Parent) 'build'
New-Item -Path $dest -ItemType Directory -Force | Out-Null
& $csc /nologo /target:library /noconfig /nostdlib /codepage:65001 $refs "/out:$dest\TouchLens.dll" "$PSScriptRoot\Shared.cs" "$PSScriptRoot\Engine.cs" "$PSScriptRoot\Stages.cs" "$PSScriptRoot\Navigation.cs" "$PSScriptRoot\Dock.cs" "$PSScriptRoot\Undo.cs"
if($LASTEXITCODE){throw 'Plugin compilation failed.'}
& $csc /target:winexe "/win32icon:$PSScriptRoot\..\assets\touchlens.ico" "/out:$dest\TouchLens.exe" /nologo /optimize+ /codepage:65001 /r:System.Web.Extensions.dll "/resource:$dest\TouchLens.dll,TouchLens.dll" "$PSScriptRoot\Shared.cs" "$PSScriptRoot\Setup.cs" "$PSScriptRoot\Panel.cs"
if($LASTEXITCODE){throw 'Panel compilation failed.'}
Write-Output "$dest\TouchLens.exe"

if($CompileTests){
    $testDir=Join-Path $dest 'integration'
    New-Item -ItemType Directory -Path $testDir -Force | Out-Null
    & $csc /nologo /target:library /define:TEST /noconfig /nostdlib /codepage:65001 $refs "/out:$testDir\TouchLens.dll" "$PSScriptRoot\Shared.cs" "$PSScriptRoot\Engine.cs" "$PSScriptRoot\Stages.cs" "$PSScriptRoot\Navigation.cs" "$PSScriptRoot\Dock.cs" "$PSScriptRoot\Undo.cs" "$PSScriptRoot\..\tests\Tests.cs"
    if($LASTEXITCODE){throw 'Integration test compilation failed.'}
    Write-Output 'Test-only assembly compiled in build\integration. Never install it in a real viewer.'
}

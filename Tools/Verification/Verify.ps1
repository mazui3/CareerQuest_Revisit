param([string]$UnityEditorRoot = 'C:/Program Files/Unity/Hub/Editor/2022.3.41f1/Editor')
$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Push-Location $taskRoot
$previousMonoPath = $env:MONO_PATH
try {
    & (Join-Path $PSScriptRoot 'ValidateAssetLayout.ps1')
    & (Join-Path $PSScriptRoot 'ValidateContent.ps1')
    & (Join-Path $PSScriptRoot 'ValidateActions.ps1')
    & (Join-Path $PSScriptRoot 'ValidatePlayerComposition.ps1')
    & (Join-Path $PSScriptRoot 'ValidateRetiredAssets.ps1')
    $taskOutput = Join-Path $taskRoot 'Temp/CareerQuestVerification'
    New-Item -ItemType Directory -Force -Path $taskOutput | Out-Null
    $taskRsp = Get-ChildItem Library/Bee/artifacts -Recurse -Filter Assembly-CSharp.rsp |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$taskRsp) { throw 'Open this project in Unity once to generate assembly references.' }
    $taskLines = Get-Content -LiteralPath $taskRsp.FullName
    $taskOptions = @($taskLines | Where-Object {
        $_ -notmatch '^".*\.cs"$' -and $_ -notmatch '^-(out|refout|analyzer):' -and $_ -notmatch '^/additionalfile:'
    })
    $taskSources = @($taskLines | Where-Object { $_ -match '^".*\.cs"$' -and (Test-Path -LiteralPath $_.Trim('"')) })
    $taskSources += Get-ChildItem Assets/Scripts -Recurse -Filter *.cs | ForEach-Object { '"' + $_.FullName + '"' }
    # Normalize paths to avoid listing newly imported scripts twice.
    $taskSources = $taskSources | ForEach-Object { (Resolve-Path -LiteralPath $_.Trim('"')).Path } |
        Sort-Object -Unique | ForEach-Object { '"' + $_ + '"' }
    $taskCompileRsp = Join-Path $taskOutput 'Compile.rsp'
    @($taskOptions; '-out:"' + (Join-Path $taskOutput 'CareerQuest.CompileCheck.dll') + '"'; $taskSources) |
        Set-Content -LiteralPath $taskCompileRsp -Encoding UTF8
    $taskDotnet = Join-Path $UnityEditorRoot 'Data/NetCoreRuntime/dotnet.exe'
    $taskCompiler = Join-Path $UnityEditorRoot 'Data/DotNetSdkRoslyn/csc.dll'
    & $taskDotnet $taskCompiler ('@' + $taskCompileRsp)
    if ($LASTEXITCODE -ne 0) { throw 'Unity script compilation failed.' }
    Write-Output 'PASS: compiled project scripts against the imported Unity/QFramework/UIKit assemblies.'

    # Run the pure gameplay systems against the real QFramework implementation.
    $taskTestOptions = @($taskOptions | Where-Object { $_ -notmatch '^-target:' })
    $taskTestOptions += '-target:exe'
    $taskTestOptions += '-out:"' + (Join-Path $taskOutput 'CareerQuest.Regression.exe') + '"'
    $taskTestOptions += Get-ChildItem Assets/Scripts/Architecture -Filter *.cs |
        Where-Object Name -ne 'CareerQuestRuntime.cs' | ForEach-Object { '"' + $_.FullName + '"' }
    $taskTestOptions += '"' + (Join-Path $taskRoot 'Assets/Scripts/Player/PlayerInputMode.cs') + '"'
    $taskTestOptions += Get-ChildItem $PSScriptRoot -Filter *.cs | ForEach-Object { '"' + $_.FullName + '"' }
    $taskTestRsp = Join-Path $taskOutput 'Regression.rsp'
    $taskTestOptions | Set-Content -LiteralPath $taskTestRsp -Encoding UTF8
    & $taskDotnet $taskCompiler ('@' + $taskTestRsp)
    if ($LASTEXITCODE -ne 0) { throw 'Regression test compilation failed.' }
    $env:MONO_PATH = (Join-Path $taskRoot 'Library/ScriptAssemblies') + ';' + (Join-Path $UnityEditorRoot 'Data/Managed/UnityEngine')
    & (Join-Path $UnityEditorRoot 'Data/MonoBleedingEdge/bin/mono.exe') (Join-Path $taskOutput 'CareerQuest.Regression.exe')
    if ($LASTEXITCODE -ne 0) { throw 'Regression checks failed.' }
} finally {
    $env:MONO_PATH = $previousMonoPath
    Pop-Location
}

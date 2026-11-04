$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
foreach ($taskDirectory in @('Assets/Art/Sprites','Assets/Art/Animations','Assets/Audio/Music','Assets/Audio/SFX','Assets/Data/Actions')) {
    $taskPath = Join-Path $taskRoot $taskDirectory
    if (!(Test-Path -LiteralPath $taskPath -PathType Container) -or !(Test-Path -LiteralPath ($taskPath + '.meta'))) {
        throw ('Missing organized asset directory or metadata: ' + $taskDirectory)
    }
}
foreach ($taskOld in @('Assets/Image','Assets/Animation','Assets/Music','Assets/Resources/CareerQuest/Actions')) {
    if ((Test-Path -LiteralPath (Join-Path $taskRoot $taskOld)) -or (Test-Path -LiteralPath (Join-Path $taskRoot ($taskOld + '.meta')))) {
        throw ('Old asset directory or orphan metadata remains: ' + $taskOld)
    }
}
$taskGuids = [Collections.Generic.HashSet[string]]::new()
$taskCount = 0
foreach ($taskDirectory in @('Assets/Art','Assets/Audio','Assets/Data')) {
    foreach ($taskFile in Get-ChildItem (Join-Path $taskRoot $taskDirectory) -Recurse -File) {
        if ($taskFile.Extension -eq '.meta') {
            $taskAsset = $taskFile.FullName.Substring(0, $taskFile.FullName.Length - 5)
            if (!(Test-Path -LiteralPath $taskAsset)) { throw ('Orphan asset metadata: ' + $taskFile.FullName) }
            $taskGuid = [regex]::Match([IO.File]::ReadAllText($taskFile.FullName), '(?m)^guid: ([a-f0-9]{32})').Groups[1].Value
            if (!$taskGuid -or !$taskGuids.Add($taskGuid)) { throw ('Missing or duplicate asset GUID: ' + $taskFile.FullName) }
        }
        else {
            if (!(Test-Path -LiteralPath ($taskFile.FullName + '.meta'))) { throw ('Asset is missing metadata: ' + $taskFile.FullName) }
            $taskCount++
        }
    }
}
if (!(Test-Path -LiteralPath (Join-Path $taskRoot 'Assets/Resources/CareerQuest/GameContent.asset'))) { throw 'Runtime GameContent Resources entry is missing.' }
if (!(Test-Path -LiteralPath (Join-Path $taskRoot 'Assets/Resources/DOTweenSettings.asset'))) { throw 'DOTween Resources settings were moved.' }
Write-Output ('PASS: organized asset directories, ' + $taskCount + ' assets with metadata, unique GUIDs and Resources entries validated.')

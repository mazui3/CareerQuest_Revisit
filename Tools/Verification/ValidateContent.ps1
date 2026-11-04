$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$taskCatalog = [System.IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Resources/CareerQuest/GameContent.asset'))
$taskStartingMatch = [regex]::Match($taskCatalog, '(?m)^  StartingSeconds: ([^\r\n]+)')
if (!$taskStartingMatch.Success) { throw 'Missing GameContent starting time.' }
$taskStarting = [float]::Parse($taskStartingMatch.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
if ([float]::IsNaN($taskStarting) -or [float]::IsInfinity($taskStarting) -or $taskStarting -lt 0) { throw 'GameContent starting time must be finite and nonnegative.' }
$taskIds = [System.Collections.Generic.HashSet[string]]::new()
foreach ($taskMatch in [regex]::Matches($taskCatalog, '(?m)^  - Id: ([A-Za-z][^\r\n]+)$')) {
    if (!$taskIds.Add($taskMatch.Groups[1].Value)) { throw 'Duplicate dialogue ID in GameContent.' }
}
foreach ($taskFile in Get-ChildItem (Join-Path $taskRoot 'Assets/Scripts/Managers') -Filter *.cs) {
    $taskSource = [System.IO.File]::ReadAllText($taskFile.FullName)
    foreach ($taskMatch in [regex]::Matches($taskSource, 'PlayDialogue\("([^"]+)"')) {
        if (!$taskIds.Contains($taskMatch.Groups[1].Value)) { throw ('Unconfigured dialogue: ' + $taskMatch.Groups[1].Value) }
    }
}
$taskBuildSettings = [System.IO.File]::ReadAllText((Join-Path $taskRoot 'ProjectSettings/EditorBuildSettings.asset'))
foreach ($taskMatch in [regex]::Matches($taskCatalog, '(?m)^    Scene: ([^\r\n]+)$')) {
    $taskScene = $taskMatch.Groups[1].Value
    if (!(Test-Path -LiteralPath (Join-Path $taskRoot ('Assets/Scenes/' + $taskScene + '.unity')))) {
        throw ('Configured route scene is missing: ' + $taskScene)
    }
    if ($taskBuildSettings -notmatch ('enabled: 1\r?\n    path: Assets/Scenes/' + [regex]::Escape($taskScene) + '\.unity')) {
        throw ('Route scene is not enabled in Build Settings: ' + $taskScene)
    }
}
foreach ($taskPanel in @('UIDialoguePanel', 'UIGameHUD')) {
    $taskPrefabPath = Join-Path $taskRoot ('Assets/UI/' + $taskPanel + '.prefab')
    $taskPrefab = [System.IO.File]::ReadAllText($taskPrefabPath)
    $taskGuid = ([regex]::Match([System.IO.File]::ReadAllText($taskPrefabPath + '.meta'), 'guid: ([a-f0-9]+)')).Groups[1].Value
    $taskReference = [regex]::Match($taskCatalog, ('(?m)^  \w+Prefab: \{fileID: (\d+), guid: ' + $taskGuid + ', type: 3\}'))
    if (!$taskReference.Success -or $taskPrefab -notmatch ('--- !u!1 &' + $taskReference.Groups[1].Value + '\r?\n')) {
        throw ('Catalog references the wrong prefab root: ' + $taskPanel)
    }
    $taskScriptPath = Join-Path $taskRoot ('Assets/Scripts/UI/Scripts/' + $taskPanel + '.cs')
    $taskScriptGuid = ([regex]::Match([System.IO.File]::ReadAllText($taskScriptPath + '.meta'), 'guid: ([a-f0-9]+)')).Groups[1].Value
    if ($taskPrefab -notmatch ('m_Script: \{fileID: 11500000, guid: ' + $taskScriptGuid)) { throw ('Wrong panel script: ' + $taskPanel) }
    $taskBindings = if ($taskPanel -eq 'UIDialoguePanel') { @('DialogText','DialogName') } else { @('Timer') }
    foreach ($taskBinding in $taskBindings) {
        if ($taskPrefab -notmatch ('(?m)^  ' + $taskBinding + ': \{fileID: [1-9][0-9]*\}')) { throw ('Missing panel binding: ' + $taskBinding) }
    }
}
$taskContentGuid = ([regex]::Match([System.IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Scripts/Content/GameContent.cs.meta')), 'guid: ([a-f0-9]+)')).Groups[1].Value
if ($taskCatalog -notmatch ('m_Script: \{fileID: 11500000, guid: ' + $taskContentGuid)) { throw 'GameContent script GUID does not match.' }
Write-Output ('PASS: ' + $taskIds.Count + ' configured dialogues, scene routes and generated prefab bindings validated.')

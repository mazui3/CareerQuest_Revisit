$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$taskRetired = @{
    'Assets/Scripts/Helpers/DataTracker.cs' = 'c076bc852c8b3ba4d8ca526dbdc1270e'
    'Assets/Scripts/Managers/UIManager.cs' = 'f25c7985aad65f8448bac7c4441b119f'
    'Assets/Scripts/Helpers/Timer.cs' = 'cc584751defaad24b8c1f3bcff6a6ae8'
    'Assets/Scripts/Helpers/DictionaryDialogs.cs' = '6ce4222c96070c1468decb850cfeaf47'
    'Assets/Scripts/Helpers/SceneChange.cs' = '42473255a2374114a8bf59b18fc7d220'
}
foreach ($taskPath in $taskRetired.Keys) {
    if ((Test-Path -LiteralPath (Join-Path $taskRoot $taskPath)) -or
        (Test-Path -LiteralPath (Join-Path $taskRoot ($taskPath + '.meta')))) {
        throw ('Retired script is still present: ' + $taskPath)
    }
}
$taskGuidPattern = ($taskRetired.Values | ForEach-Object { [regex]::Escape($_) }) -join '|'
$taskAssets = foreach ($taskDirectory in @('Assets/Scenes','Assets/Prefabs','Assets/UI','Assets/Resources','Assets/Data')) {
    Get-ChildItem -LiteralPath (Join-Path $taskRoot $taskDirectory) -Recurse -File |
        Where-Object Extension -in @('.unity','.prefab','.asset','.playable')
}
foreach ($taskAsset in $taskAssets) {
    $taskSource = [System.IO.File]::ReadAllText($taskAsset.FullName)
    if ($taskSource -match $taskGuidPattern) { throw ('Retired script GUID is referenced by ' + $taskAsset.FullName) }
    if ($taskSource -match '(?m)^\s*(m_TargetAssemblyTypeName|value): (DataTracker|UIManager|Timer|DictionaryDialogs|SceneChange), Assembly-CSharp') {
        throw ('Retired UnityEvent target in ' + $taskAsset.FullName)
    }
    if ($taskSource -match 'propertyPath: m_ActionEvents\.Array\.data\[[2345]\]\.m_PersistentCalls\.m_Calls\.Array\.data') {
        throw ('Retired debug input override in ' + $taskAsset.FullName)
    }
}
$taskDeletedIds = @{
    'Assets/Scenes/SampleScene.unity' = @(1988661075,1988661076,1988661077,1988661078,1988661079)
    'Assets/Scenes/SampleScene-Amy.unity' = @(1988661075,1988661076,1988661077,1988661078)
    'Assets/Scenes/Opening.unity' = @(1422141841,1422141842,1422141843)
    'Assets/Scenes/MiniLevels.unity' = @(1216769858,1216769859,1216769860)
}
foreach ($taskPath in $taskDeletedIds.Keys) {
    $taskScenePath = Join-Path $taskRoot $taskPath
    # An old sample scene may itself have been removed; there are then no objects to audit.
    if (!(Test-Path -LiteralPath $taskScenePath)) { continue }
    $taskSource = [System.IO.File]::ReadAllText($taskScenePath)
    foreach ($taskId in $taskDeletedIds[$taskPath]) {
        if ($taskSource -match ('fileID: ' + $taskId + '[,}]')) { throw ('Dangling removed object reference: ' + $taskPath + ' / ' + $taskId) }
    }
}
$taskPlayer = [System.IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Prefabs/Player.prefab'))
$taskExpected = @(
    '9a367c54-6d6a-4479-885f-55e5d7584504',
    'f020f2e5-7b82-4580-bc33-b1ec79745976',
    '885e371b-2ad5-457b-a60e-22fde0d1a938',
    '61965b61-892d-4382-8ffc-35476270f15b',
    'e55564ba-8b1a-48c0-af4e-0396e5ee136a',
    '1a5348a0-e346-4790-a868-e93ce6088101',
    '1dae356e-5074-460e-b9ba-d56fefe6ae09',
    'b513e958-a918-4eac-895e-5b319a71eb4e',
    '248fe9c5-d9a7-4f7a-b0b0-f68af068deb3',
    '9a209130-83e4-48c4-a012-fec8bd679ab2'
)
$taskActual = @([regex]::Matches($taskPlayer, 'm_ActionId: ([^\r\n]+)') | ForEach-Object { $_.Groups[1].Value })
if (($taskExpected -join '|') -ne ($taskActual -join '|')) { throw 'Player input event IDs/order changed; scene overrides may be invalid.' }
$taskSlots = @([regex]::Matches($taskPlayer, '(?ms)^  - m_PersistentCalls:\r?\n.*?^    m_ActionName:[^\r\n]*'))
foreach ($taskIndex in @(2,3,4,5)) {
    if ($taskSlots[$taskIndex].Value -notmatch 'm_Calls: \[\]') { throw 'Retired input callbacks are not empty.' }
}
foreach ($taskIndex in @(0,1,6,7,8,9)) {
    if ($taskSlots[$taskIndex].Value -notmatch 'm_MethodName: \w+') { throw ('Gameplay input callback was removed: ' + $taskIndex) }
}
Write-Output 'PASS: retired scripts, asset GUIDs, removed object references and preserved gameplay input bindings validated.'


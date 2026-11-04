$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$taskPrefab = [IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Prefabs/Player.prefab'))
$taskPrefabGuid = [regex]::Match([IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Prefabs/Player.prefab.meta')), 'guid: ([a-f0-9]+)').Groups[1].Value
$taskBlocks = @{}
foreach ($taskMatch in [regex]::Matches($taskPrefab, '(?ms)^--- !u!\d+ &(\d+)\r?\n.*?(?=^--- !u!|\z)')) {
    $taskId = $taskMatch.Groups[1].Value
    if ($taskBlocks.ContainsKey($taskId)) { throw ('Duplicate prefab fileID: ' + $taskId) }
    $taskBlocks[$taskId] = $taskMatch.Value
}
$taskModules = @{}
foreach ($taskName in @('PlayerController','PlayerAppearance')) {
    $taskGuid = [regex]::Match([IO.File]::ReadAllText((Join-Path $taskRoot ('Assets/Scripts/Player/' + $taskName + '.cs.meta'))), 'guid: ([a-f0-9]+)').Groups[1].Value
    $taskMatches = @($taskBlocks.Keys | Where-Object { $taskBlocks[$_] -match ('m_Script: \{fileID: 11500000, guid: ' + $taskGuid + ',') })
    if ($taskMatches.Count -ne 1) { throw ('Player prefab must contain one ' + $taskName) }
    $taskModules[$taskName] = $taskMatches[0]
}
$taskController = $taskBlocks[$taskModules.PlayerController]
$taskObjectId = [regex]::Match($taskController, 'm_GameObject: \{fileID: (\d+)\}').Groups[1].Value
foreach ($taskName in $taskModules.Keys) {
    $taskId = $taskModules[$taskName]
    if ($taskBlocks[$taskId] -notmatch ('m_GameObject: \{fileID: ' + $taskObjectId + '\}')) { throw ('Player module belongs to the wrong object: ' + $taskName) }
    if ($taskBlocks[$taskObjectId] -notmatch ('component: \{fileID: ' + $taskId + '\}')) { throw ('Player module is not attached: ' + $taskName) }
}
$taskFields = @{ _appearance='PlayerAppearance' }
foreach ($taskField in $taskFields.Keys) {
    if ($taskController -notmatch ('(?m)^  ' + $taskField + ': \{fileID: ' + $taskModules[$taskFields[$taskField]] + '\}\r?$')) {
        throw ('PlayerController reference is missing or has the wrong type: ' + $taskField)
    }
}
foreach ($taskVariant in @('_default','_tie','_socks','_tieAndSocks')) {
    $taskVariantMatch = [regex]::Match($taskBlocks[$taskModules.PlayerAppearance], ('(?m)^  ' + $taskVariant + ':\r?\n    Sprite: \{fileID: (\d+)\}\r?\n    Animator: \{fileID: (\d+)\}'))
    if (!$taskVariantMatch.Success) { throw ('Missing appearance variant: ' + $taskVariant) }
    $taskSprite = $taskVariantMatch.Groups[1].Value
    $taskAnimator = $taskVariantMatch.Groups[2].Value
    if (!$taskBlocks.ContainsKey($taskSprite) -or !$taskBlocks.ContainsKey($taskAnimator) -or
        $taskBlocks[$taskAnimator] -notmatch ('m_GameObject: \{fileID: ' + $taskSprite + '\}')) {
        throw ('Broken appearance binding: ' + $taskVariant)
    }
}
foreach ($taskAction in @('Sneeze','Wave','Dash')) {
    $taskGuid = [regex]::Match([IO.File]::ReadAllText((Join-Path $taskRoot ('Assets/Resources/CareerQuest/Actions/' + $taskAction + '.asset.meta'))), 'guid: ([a-f0-9]+)').Groups[1].Value
    if ($taskController -notmatch ('(?m)^    ' + $taskAction + ': \{fileID: 11400000, guid: ' + $taskGuid + ', type: 2\}')) {
        throw ('Action definition is not directly assigned: ' + $taskAction)
    }
}
foreach ($taskField in @('_moveSpeed','_blockDuration','_collisionImpactThreshold','HorizontalDashForce','VerticalDashForce')) {
    $taskValueMatch = [regex]::Match($taskController, ('(?m)^    ' + $taskField + ': ([^\r\n]+)'))
    if (!$taskValueMatch.Success) { throw ('Player module setting was not migrated: ' + $taskField) }
    $taskValue = [float]::Parse($taskValueMatch.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
    if ([float]::IsNaN($taskValue) -or [float]::IsInfinity($taskValue)) { throw ('Invalid player module setting: ' + $taskField) }
}
$taskPlainNames = @('PlayerInputMode','PlayerAbilityStatus','PlayerActionController','PlayerMovement','PlayerInteract','PlayerSneeze','PlayerWave','PlayerDash')
$taskPlainGuids = @($taskPlainNames | ForEach-Object {
    [regex]::Match([IO.File]::ReadAllText((Join-Path $taskRoot ('Assets/Scripts/Player/' + $_ + '.cs.meta'))), 'guid: ([a-f0-9]+)').Groups[1].Value
})
$taskPlainPattern = 'm_Script: \{fileID: 11500000, guid: (' + ($taskPlainGuids -join '|') + '),'
foreach ($taskFolder in @('Assets/Prefabs','Assets/Scenes','Assets/UI')) {
    foreach ($taskAsset in Get-ChildItem (Join-Path $taskRoot $taskFolder) -Recurse -File | Where-Object Extension -in @('.prefab','.unity')) {
        if ([IO.File]::ReadAllText($taskAsset.FullName) -match $taskPlainPattern) { throw ('Plain C# module is still attached as a component: ' + $taskAsset.Name) }
    }
}
$taskRootScripts = @($taskBlocks.Values | Where-Object { $_ -match 'm_Script:' -and $_ -match ('m_GameObject: \{fileID: ' + $taskObjectId + '\}') })
if ($taskRootScripts.Count -ne 3) { throw 'Player root must contain three script components: PlayerInput, PlayerController and PlayerAppearance.' }
$taskInput = @($taskBlocks.Values | Where-Object { $_ -match '(?m)^  m_ActionEvents:' })
if ($taskInput.Count -ne 1) { throw 'Player prefab must have one input event list.' }
$taskSlots = @([regex]::Matches($taskInput[0], '(?ms)^  - m_PersistentCalls:\r?\n.*?^    m_ActionName:[^\r\n]*'))
$taskCallbacks = @{ 0='OnMove'; 1='OnSneeze'; 6='OnAdvanceDialogue'; 7='OnInteract'; 8='OnWave'; 9='OnDash' }
foreach ($taskIndex in $taskCallbacks.Keys) {
    $taskSlot = $taskSlots[$taskIndex].Value
    if ($taskSlot -notmatch ('m_Target: \{fileID: ' + $taskModules.PlayerController + '\}') -or
        $taskSlot -notmatch 'm_TargetAssemblyTypeName: PlayerController, Assembly-CSharp' -or
        $taskSlot -notmatch ('m_MethodName: ' + $taskCallbacks[$taskIndex] + '\r?\n')) {
        throw ('Player input is not bound to the unified controller: ' + $taskCallbacks[$taskIndex])
    }
}
foreach ($taskScene in Get-ChildItem (Join-Path $taskRoot 'Assets/Scenes') -Filter *.unity) {
    $taskSource = [IO.File]::ReadAllText($taskScene.FullName)
    if ($taskSource -match '(?m)^  _player(Sneeze|Wave|Dash):') { throw ('Scene still holds old skill references: ' + $taskScene.Name) }
    foreach ($taskInstance in [regex]::Matches($taskSource, '(?ms)^--- !u!1001 &\d+\r?\n.*?(?=^--- !u!|\z)')) {
        if ($taskInstance.Value -notmatch ('m_SourcePrefab: \{fileID: \d+, guid: ' + $taskPrefabGuid)) { continue }
        foreach ($taskReference in [regex]::Matches($taskInstance.Value, ('target: \{fileID: (\d+), guid: ' + $taskPrefabGuid))) {
            if (!$taskBlocks.ContainsKey($taskReference.Groups[1].Value)) { throw ('Scene override targets a missing prefab object: ' + $taskScene.Name) }
        }
        if ($taskInstance.Value -match 'propertyPath: (m_ActionEvents\.|On(PickUpInRange|DoorInRange)\.)') {
            throw ('Scene still overrides retired input/prompt bindings: ' + $taskScene.Name)
        }
        $taskRemoved = [regex]::Match($taskInstance.Value, '(?ms)^    m_RemovedComponents:.*?(?=^    m_RemovedGameObjects:)').Value
        foreach ($taskId in $taskModules.Values) {
            if ($taskRemoved -match ('fileID: ' + $taskId + ',')) { throw ('Scene removes a required player module: ' + $taskScene.Name) }
        }
    }
}
$taskFinal = [IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Scenes/LevelFinal.unity'))
if ($taskFinal -notmatch ('(?s)target: \{fileID: ' + $taskModules.PlayerController + ', guid: ' + $taskPrefabGuid + ', type: 3\}\r?\n      propertyPath: _actionSettings.HorizontalDashForce\r?\n      value: 1\r?\n')) { throw 'Interview dash force override was lost.' }
if ($taskFinal -notmatch ('target: \{fileID: ' + $taskModules.PlayerController + ', guid: ' + $taskPrefabGuid + ', type: 3\}\r?\n      propertyPath: _abilityStatus.OnHitByChair.m_PersistentCalls.m_Calls.Array.data\[0\].m_MethodName\r?\n      value: StartHitByChairIntroDialog')) { throw 'Interview hit tutorial was not migrated to the nested status data.' }
Write-Output 'PASS: three player script components, nested module settings, appearance/config references, unified input and level bindings validated.'

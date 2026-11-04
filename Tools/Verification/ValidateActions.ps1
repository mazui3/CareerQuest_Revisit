$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$taskDefinitionGuid = [regex]::Match([IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Scripts/Content/PlayerActionDefinition.cs.meta')), 'guid: ([a-f0-9]+)').Groups[1].Value
$taskAnimator = [IO.File]::ReadAllText((Join-Path $taskRoot 'Assets/Animation/PlayerDefault.controller'))
$taskActionNames = @('Sneeze', 'Wave', 'Dash')
$taskAudioClips = @{}
foreach ($taskMeta in Get-ChildItem (Join-Path $taskRoot 'Assets/Music/sfx') -File -Filter *.meta) {
    $taskMetaSource = [IO.File]::ReadAllText($taskMeta.FullName)
    if ($taskMetaSource -notmatch '(?m)^AudioImporter:') { continue }
    $taskClipPath = $taskMeta.FullName.Substring(0, $taskMeta.FullName.Length - 5)
    if (!(Test-Path -LiteralPath $taskClipPath) -or (Get-Item -LiteralPath $taskClipPath).Length -eq 0) { throw ('Missing/empty action sound: ' + $taskClipPath) }
    $taskClipGuid = [regex]::Match($taskMetaSource, 'guid: ([a-f0-9]+)').Groups[1].Value
    $taskAudioClips[$taskClipGuid] = $taskClipPath
}
for ($taskIndex = 0; $taskIndex -lt $taskActionNames.Count; $taskIndex++) {
    $taskName = $taskActionNames[$taskIndex]
    $taskPath = Join-Path $taskRoot ('Assets/Resources/CareerQuest/Actions/' + $taskName + '.asset')
    $taskAsset = [IO.File]::ReadAllText($taskPath)
    if ($taskAsset -notmatch ('m_Script: \{fileID: 11500000, guid: ' + $taskDefinitionGuid + ', type: 3\}')) {
        throw ('Invalid action script reference: ' + $taskName)
    }
    if ($taskAsset -notmatch ('(?m)^  Id: ' + $taskIndex + '\r?$')) { throw ('Action ID does not match Resources lookup: ' + $taskName) }
    $taskTimings = @{}
    foreach ($taskField in @('Duration', 'EffectDelay', 'Cooldown')) {
        $taskMatch = [regex]::Match($taskAsset, ('(?m)^  ' + $taskField + ': ([^\r\n]+)'))
        if (!$taskMatch.Success) { throw ('Missing action timing: ' + $taskName + '.' + $taskField) }
        $taskValue = [float]::Parse($taskMatch.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
        if ([float]::IsNaN($taskValue) -or [float]::IsInfinity($taskValue) -or $taskValue -lt 0) {
            throw ('Invalid action timing: ' + $taskName + '.' + $taskField)
        }
        $taskTimings[$taskField] = $taskValue
    }
    if ($taskTimings.EffectDelay -gt $taskTimings.Duration) { throw ('Effect occurs after action ends: ' + $taskName) }
    $taskSound = [regex]::Match($taskAsset, '(?m)^  StartSound: \{fileID: 8300000, guid: ([a-f0-9]+), type: 3\}')
    if (!$taskSound.Success -or !$taskAudioClips.ContainsKey($taskSound.Groups[1].Value)) { throw ('Missing/invalid action sound binding: ' + $taskName) }
    $taskVolumeMatch = [regex]::Match($taskAsset, '(?m)^  SoundVolume: ([^\r\n]+)')
    if (!$taskVolumeMatch.Success) { throw ('Missing action sound volume: ' + $taskName) }
    $taskVolume = [float]::Parse($taskVolumeMatch.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
    if ([float]::IsNaN($taskVolume) -or [float]::IsInfinity($taskVolume) -or $taskVolume -lt 0 -or $taskVolume -gt 1) { throw ('Invalid action sound volume: ' + $taskName) }
    if ($taskAsset -notmatch '(?m)^  Movement: [012]\r?$') { throw ('Invalid action movement requirement: ' + $taskName) }
    foreach ($taskField in @('BlocksMovement', 'BlocksJump')) {
        if ($taskAsset -notmatch ('(?m)^  ' + $taskField + ': [01]\r?$')) { throw ('Missing action restriction: ' + $taskName + '.' + $taskField) }
    }
    foreach ($taskField in @('AnimationTrigger', 'AnimationBool')) {
        $taskMatch = [regex]::Match($taskAsset, ('(?m)^  ' + $taskField + ': *([^\r\n]*)'))
        $taskParameter = $taskMatch.Groups[1].Value.Trim()
        if ($taskParameter -and $taskAnimator -notmatch ('(?m)^  - m_Name: ' + [regex]::Escape($taskParameter) + '\r?$')) {
            throw ('Unknown action animation parameter: ' + $taskName + '.' + $taskParameter)
        }
    }
}
Write-Output 'PASS: action assets, IDs, timing, animation parameters, sound clips/volumes and script references validated.'

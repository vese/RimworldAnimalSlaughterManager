# The game's HediffDefs with their inherited fields resolved (ParentName chains), one line per concrete def.
param([string]$DataRoot)
# The game's Data folder: the argument, or RIMWORLD_GAME_DIR of the repository's .env plus \Data.
if (-not $DataRoot) {
    $envFile = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))) '.env'
    $line = if (Test-Path $envFile) { Get-Content $envFile | Where-Object { $_ -like 'RIMWORLD_GAME_DIR=*' } | Select-Object -First 1 }
    if ($line) { $DataRoot = Join-Path $line.Substring('RIMWORLD_GAME_DIR='.Length) 'Data' }
}
if (-not $DataRoot -or -not (Test-Path $DataRoot)) { throw "the game's Data folder: -DataRoot <game folder>\Data, or RIMWORLD_GAME_DIR in .env of the repository" }
$root = $DataRoot
$all = @{}
foreach ($dlc in 'Core','Royalty','Ideology','Biotech','Anomaly','Odyssey') {
    Get-ChildItem (Join-Path $root "$dlc\Defs") -Recurse -Filter *.xml | ForEach-Object {
        $text = Get-Content -Raw -Encoding UTF8 $_.FullName
        if ($text -notmatch '<HediffDef\b') { return }
        try { $x = [xml]$text } catch { return }
        foreach ($h in @($x.Defs.HediffDef)) {
            if ($null -eq $h) { continue }
            $all[[string]$h.Name + '|' + [string]$h.defName] = $h
        }
    }
}
function Get-Field($node, $name) {
    $n = $node.SelectSingleNode($name)
    if ($null -eq $n) { return $null }
    return $n.InnerText
}
# The value of a field as the def sees it: its own, else the nearest ancestor's.
function Effective($node, $name) {
    $cur = $node
    while ($null -ne $cur) {
        $v = Get-Field $cur $name
        if ($null -ne $v) { return $v }
        $parent = $cur.GetAttribute('ParentName')
        if ($parent -eq 'BaseHediff') { return $null }
        if ([string]::IsNullOrEmpty($parent)) { return $null }
        $key = $all.Keys | Where-Object { $_.StartsWith($parent + '|') } | Select-Object -First 1
        if ($null -eq $key) { return $null }
        $cur = $all[$key]
    }
    return $null
}
$rows = foreach ($key in $all.Keys) {
    $h = $all[$key]
    if ([string]$h.Abstract -eq 'True') { continue }
    [pscustomobject]@{
        Def = [string]$h.defName; Label = (Effective $h 'label'); Class = (Effective $h 'hediffClass')
        Sick = (Effective $h 'makesSickThought'); Bad = (Effective $h 'isBad'); Part = (Effective $h 'countsAsAddedPartOrImplant')
        Tend = (Effective $h 'tendable'); Scenario = (Effective $h 'scenarioCanAdd'); Parent = ($h.GetAttribute('ParentName'))
        Infection = (Effective $h 'isInfection')
    }
}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $PSScriptRoot 'effective.csv')
"concrete: " + $rows.Count
"--- effective class"
$rows | Group-Object Class | Sort-Object Count -Descending | ForEach-Object { "{0,4}  {1}" -f $_.Count, ($_.Name -replace '^Verse\.','') }
"--- flags among non-disease"
$rows | Where-Object { $_.Sick -ne 'true' } | Group-Object Class, Part, Bad | Sort-Object Count -Descending | Select-Object -First 30 | ForEach-Object { "{0,4}  {1}" -f $_.Count, $_.Name }

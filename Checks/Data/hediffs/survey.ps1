# Surveys the game's HediffDefs (all DLC data folders): what there is besides the diseases and the traits.
param([string]$DataRoot)
# The game's Data folder: the argument, or RIMWORLD_GAME_DIR of the repository's .env plus \Data.
if (-not $DataRoot) {
    $envFile = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))) '.env'
    $line = if (Test-Path $envFile) { Get-Content $envFile | Where-Object { $_ -like 'RIMWORLD_GAME_DIR=*' } | Select-Object -First 1 }
    if ($line) { $DataRoot = Join-Path $line.Substring('RIMWORLD_GAME_DIR='.Length) 'Data' }
}
if (-not $DataRoot -or -not (Test-Path $DataRoot)) { throw "the game's Data folder: -DataRoot <game folder>\Data, or RIMWORLD_GAME_DIR in .env of the repository" }
$root = $DataRoot
$rows = foreach ($dlc in 'Core','Royalty','Ideology','Biotech','Anomaly','Odyssey') {
    Get-ChildItem (Join-Path $root "$dlc\Defs") -Recurse -Filter *.xml | ForEach-Object {
        $text = Get-Content -Raw -Encoding UTF8 $_.FullName
        if ($text -notmatch '<HediffDef\b') { return }
        try { $x = [xml]$text } catch { return }
        foreach ($h in @($x.Defs.HediffDef)) {
            if ($null -eq $h) { continue }
            [pscustomobject]@{
                Dlc = $dlc; File = $_.Name; Def = [string]$h.defName; Abstract = [string]$h.Abstract
                Label = [string]$h.label; Class = [string]$h.hediffClass
                Sick = [string]$h.makesSickThought; Bad = [string]$h.isBad; Part = [string]$h.countsAsAddedPartOrImplant
                Tend = [string]$h.tendable; Severity = [string]$h.initialSeverity; Infection = [string]$h.isInfection
            }
        }
    }
}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $PSScriptRoot 'hediffs.csv')
"total concrete: " + ($rows | Where-Object { $_.Abstract -ne 'True' }).Count
"--- by class"
$rows | Where-Object { $_.Abstract -ne 'True' } | Group-Object Class | Sort-Object Count -Descending | ForEach-Object { "{0,4}  {1}" -f $_.Count, ($_.Name -replace '^Verse\.','' -replace '^ RimWorld\.','') }
"--- sick thought (diseases): " + ($rows | Where-Object { $_.Abstract -ne 'True' -and $_.Sick -eq 'true' }).Count
"--- not sick, by dlc"
$rows | Where-Object { $_.Abstract -ne 'True' -and $_.Sick -ne 'true' } | Group-Object Dlc | ForEach-Object { "{0,4}  {1}" -f $_.Count, $_.Name }

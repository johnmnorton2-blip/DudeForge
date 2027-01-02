# Run from Windows PowerShell 5.1 to test the independent profile logic.
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path (Split-Path $PSScriptRoot -Parent) 'CombatProfile.cs')
function Assert-Equal($Actual, $Expected, $Message) {
    if ($Actual -ne $Expected) {
        throw "$Message (expected $Expected, got $Actual)"
    }
}
$p = New-Object DudeForge.CombatProfile
Assert-Equal ([DudeForge.CombatProfile]::StatIds.Length) 31 '31 individual controls'
Assert-Equal ($p.ActivePathCount(1, $true)) 0 'normal defaults'
Assert-Equal ($p.ActivePathCount(5, $true)) 32 'master affects original paths, not extra DPS'
Assert-Equal ($p.Config(32, 5, $true)) 1 'no redundant extra DPS multiplier'
$p.SetOverride(2, 1)
foreach ($path in 2, 4, 5) {
    Assert-Equal ($p.Config($path, 5, $true)) 1 'all attack speed paths use override'
}
$p.SetOverride(0, 8)
Assert-Equal ($p.Config(0, 5, $true)) 8 'custom damage'
Assert-Equal ($p.Config(0, 2, $true)) 8 'master cannot overwrite a custom stat'
Assert-Equal ($p.Config(31, 2, $true)) 2 'health follows master'
$p.SetOverride(26, 10)
Assert-Equal ($p.Config(26, 5, $true)) 2 'size cap'
$p.SetOverride(32, 3)
Assert-Equal ($p.Config(32, 5, $true)) 3 'independent ability DPS'
Assert-Equal ($p.CustomCount()) 4 'custom count'
Assert-Equal ($p.ActivePathCount(5, $false)) 0 'disable suppresses all overrides'
$p.Reset()
Assert-Equal ($p.CustomCount()) 0 'clear overrides'
Assert-Equal ($p.Config(2, 4, $true)) 4 'follow master restored'
Assert-Equal ($p.ActivePathCount(1, $true)) 0 'reset all restores baseline'
$p.SetOverride(31, 4)
Assert-Equal ($p.ActivePathCount(1, $true)) 1 'custom-only mode with master at one'
Write-Host 'PASS: individual profiles, master inheritance, ability DPS, disable, size cap and reset.'

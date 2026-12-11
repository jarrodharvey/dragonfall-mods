# Print BepInEx log lines matching a pattern (default: plugin load, layout and error lines).
param([string]$pattern = "Loading \[|Dialogue|Enemy|Error|Exception|Chainloader startup|Layout|Captured", [int]$tail = 0)
$log = Join-Path (Resolve-Path "C:\Program Files (x86)\Steam\steamapps\common\Shadowrun Dragonfall*").Path "BepInEx\LogOutput.log"
$lines = Get-Content $log
if ($tail -gt 0) { $lines = $lines | Select-Object -Last $tail }
$lines | Select-String -Pattern $pattern | ForEach-Object { $_.Line }

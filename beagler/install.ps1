# Copy the built plugins into BepInEx\plugins. Run only with the game closed (loaded DLLs are locked).
$ErrorActionPreference = "Stop"
$g = (Resolve-Path "C:\Program Files (x86)\Steam\steamapps\common\Shadowrun Dragonfall*").Path
if (Get-Process -Name Dragonfall -ErrorAction SilentlyContinue) { throw "Game still running - quit it first" }
foreach ($n in "DialogueFont","EnemyHighlight") {
  Copy-Item "$PSScriptRoot\$n.dll" "$g\BepInEx\plugins\$n.dll" -Force
  Write-Output "$n installed"
}

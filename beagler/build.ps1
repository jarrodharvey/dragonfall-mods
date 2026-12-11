# Compile every plugin in this folder with the .NET 3.5 compiler (C# 3 only: no optional/named args).
# deploy.sh copies the .cs files and these scripts to %USERPROFILE%\dfmods before running this.
$ErrorActionPreference = "Stop"
$g = (Resolve-Path "C:\Program Files (x86)\Steam\steamapps\common\Shadowrun Dragonfall*").Path
$out = $PSScriptRoot
$refs = "/r:`"$g\Dragonfall_Data\Managed\Assembly-CSharp.dll`" /r:`"$g\Dragonfall_Data\Managed\UnityEngine.dll`" /r:`"$g\BepInEx\core\BepInEx.dll`" /r:`"$g\BepInEx\core\0Harmony.dll`""
foreach ($n in "DialogueFont","EnemyHighlight") {
  $cmd = "C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe /nologo /target:library /out:`"$out\$n.dll`" $refs `"$out\$n.cs`""
  cmd /c $cmd
  if ($LASTEXITCODE -ne 0) { throw "$n build failed" }
  Write-Output "$n built"
}

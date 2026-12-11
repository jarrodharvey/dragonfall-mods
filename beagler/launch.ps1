# Launch Dragonfall in the interactive desktop session. A process started straight from ssh lands in
# session 0 (invisible) and exits, so go through a one-off scheduled task with /it instead.
$s = (Get-ItemProperty HKCU:\Software\Valve\Steam).SteamExe
$cmd = "$PSScriptRoot\launch_dragonfall.cmd"
Set-Content $cmd "start `"`" `"$s`" -applaunch 300550"
schtasks /create /tn LaunchDragonfall /tr $cmd /sc once /st 00:00 /it /f | Out-Null
schtasks /run /tn LaunchDragonfall
Start-Sleep 45
tasklist /fo csv /nh | Select-String -Pattern 'steam.exe|Dragonfall'
schtasks /delete /tn LaunchDragonfall /f | Out-Null

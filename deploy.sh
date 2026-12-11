#!/bin/zsh
# Usage: ./deploy.sh build    copy sources + scripts to the Windows PC and compile (safe while the game runs)
#        ./deploy.sh install  copy built DLLs into BepInEx\plugins (game must be closed)
#        ./deploy.sh launch   start Steam + Dragonfall in the desktop session
#        ./deploy.sh log [pattern]   show matching BepInEx log lines
#        ./deploy.sh resolution W H  set the Windows display resolution (desktop session)
# The Windows machine is reached by an ssh host alias: DFMODS_HOST, default "beagler".
# Files go to a dfmods folder in that user's home directory.
set -e
cd "${0:A:h}"
HOST="${DFMODS_HOST:-beagler}"
run() { ssh "$HOST" "powershell -NoProfile -ExecutionPolicy Bypass -File \"%USERPROFILE%\\dfmods\\$1\"" "${@:2}"; }
case "$1" in
  build)
    ssh "$HOST" 'cmd /c "if not exist %USERPROFILE%\dfmods mkdir %USERPROFILE%\dfmods"'
    scp -q plugins/*/*.cs beagler/*.ps1 "$HOST:dfmods/"
    run build.ps1 ;;
  install) run install.ps1 ;;
  launch)  run launch.ps1 ;;
  log)     if [[ -n "$2" ]]; then run log.ps1 -pattern "\"$2\""; else run log.ps1; fi ;;
  resolution)
    [[ -n "$2" && -n "$3" ]] || { echo "usage: ./deploy.sh resolution WIDTH HEIGHT"; exit 1; }
    scp -q beagler/set-resolution.ps1 "$HOST:dfmods/"
    ssh "$HOST" "cmd /c \"echo powershell -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File %USERPROFILE%\\dfmods\\set-resolution.ps1 $2 $3> %USERPROFILE%\\dfmods\\setres.cmd & schtasks /create /tn DfSetRes /tr %USERPROFILE%\\dfmods\\setres.cmd /sc once /st 00:00 /it /f >nul 2>nul & schtasks /run /tn DfSetRes >nul & ping -n 6 127.0.0.1 >nul & schtasks /delete /tn DfSetRes /f >nul & type %USERPROFILE%\\dfmods\\set-resolution.log\"" ;;
  *) sed -n '2,7p' "$0"; exit 1 ;;
esac

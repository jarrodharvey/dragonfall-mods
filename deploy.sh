#!/bin/zsh
# Usage: ./deploy.sh build    copy sources + scripts to the Windows PC and compile (safe while the game runs)
#        ./deploy.sh install  copy built DLLs into BepInEx\plugins (game must be closed)
#        ./deploy.sh launch   start Steam + Dragonfall in the desktop session
#        ./deploy.sh log [pattern]   show matching BepInEx log lines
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
  *) sed -n '2,6p' "$0"; exit 1 ;;
esac

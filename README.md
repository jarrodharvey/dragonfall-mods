# dragonfall-mods

BepInEx plugins for **Shadowrun: Dragonfall Director's Cut**, running on a Windows PC and streamed to a Mac via Sunshine/Moonlight.

The game uses Unity 4.3.4, .NET 3.5, NGUI 2.x and BepInEx 5.4.23.6. Plugins are compiled on the Windows PC with `C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe`, which only supports C# 3: no optional or named arguments.

## Plugins

| Plugin | What it does | Keys (voice command) |
|---|---|---|
| **DialogueFont** | Enlarges conversation text. It scales `ConversationAnchor.textLabel` after `ConversationManager.ShowNodeText` runs, and the text wraps at the same panel edge. Window size is left to SRRVoices' BorderlessFullscreen, which sizes the game to the monitor as Windows reports it. The game's fonts are fixed-size bitmaps, so a scaled 18px font looks soft. F4 switches to one of the game's own larger fonts and draws it at its native size. | Insert on/off ("big text"), PageUp bigger ("text bigger"), PageDown smaller ("text smaller"), F4 cycle fonts ("next font"). Default: XLargeBold2x at 1.5×. It's a 72px high-res font the game only loads at 1080p and above, drawn down to 27px, so it stays sharp |
| **EnemyHighlight** | Gives every visible enemy a strong outline and fill. It runs as a postfix on `HUDManager.UpdateToHitLabels`. | F6 on/off ("enemy glow"), Home brighter red ("glow brighter"), End deeper red ("glow darker") |

Settings are in `BepInEx\config\jarrod.dialoguefont.cfg` and `jarrod.enemyhighlight.cfg`. Live key presses save their changes there. BepInEx rewrites cfg files from memory, so edit them by hand only while the game is closed.

Voice commands for these keys live in a separate Talon config (`shadowrun.talon`).

**Keys the game already uses:** F1–F3 (debug), F5 (quick save), F7 (fullscreen), F8 (resolution, does nothing visible), F9 (quick load), F10/F11 (debug dumps), the keypad and the arrows. SRRVoices uses keypad +/−. Keys these plugins use: Insert, Home, End, PageUp, PageDown, F4, F6. Still free: F12 (Steam screenshot).

Beagler's Windows desktop is set to 1920×1080. The game window follows it, and so does the set of fonts the game loads.

## Workflow

`deploy.sh` reaches the PC through an ssh host alias. Set `DFMODS_HOST` to yours; the default is `beagler`.

```zsh
./deploy.sh build      # copy sources + scripts to %USERPROFILE%\dfmods on the PC and compile (fine while the game runs)
./deploy.sh install    # copy the DLLs into BepInEx\plugins (the game must be closed: loaded DLLs are locked)
./deploy.sh launch     # start Steam + the game in the desktop session (not ssh's hidden session 0)
./deploy.sh log        # BepInEx log lines for plugin load / layout / errors
./deploy.sh log 'Resolution|Exception'
./deploy.sh resolution 1920 1080   # set the Windows display resolution (runs in the desktop session)
```

## Reading game code

No decompiler is installed. Use the Python packages `dnfile` and `dncil` on a copy of `Dragonfall_Data\Managed\Assembly-CSharp.dll`. Pass a method's RVA straight to `pe.get_data`; don't convert it to a file offset first.

# Installing Ore Monitor 1.0.0

**GitHub Configurable Edition** · Author — Ridas

## Requirements

Use the Windows version of FortressCraft Phoenix with its built-in mod loader. The rendering target is Unity 6000.2.7f2 with HDRP and Direct3D 12. The supported use case is local Survival. No additional mod loader is needed.

## Install or upgrade

1. Close the game. Back up your world and the entire existing `Ridas.OreMonitor` folder outside the game's Mods directory. Keep your current `config.ini` and any custom `Audio` files.
2. Check the download. From the folder containing the archive, run the following PowerShell command and compare its output with the ZIP entry in `SHA256SUMS.txt`.

   ```powershell
   Get-FileHash -Algorithm SHA256 .\Ridas.OreMonitor-1.0.0.zip
   ```

3. Open `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods` in File Explorer. Move any existing Ore Monitor folder outside Mods. A renamed copy inside Mods may still be detected.
4. Extract the ZIP directly into Mods. Avoid adding an extra folder named after the archive. The following file should exist.

   ```text
   %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1\mod.config
   ```

5. Check that `plugin_Ridas.OreMonitor.dll`, `config.ini`, `BlockPreview`, `OreMonitor` and `Xml` are beside `mod.config`. The loader uses folder version **1**. The release version is **1.0.0**.
6. Restore your custom Audio folder and merge your preferred values into the new INI. To keep all previous settings, copy your saved INI back. An existing `EmissionMultiplier=1.1` keeps its original brightness. Use `4` for the new default. See the [configuration and audio guide](README.md#configuration).
7. Launch the game, enable Ore Monitor in the mod list and open a copy of your world. Look for `[OreMonitor] Ridas 1.0.0 registered` in `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`. Check that the monitor appears in the handbook and that an existing monitor retains BASE.

## Troubleshooting

- **Mod missing** — Check the exact path above, the DLL and duplicate folders. Keep the original folder name and numeric version.
- **Display missing** — Check the graphics backend and the log for an asset verification error. Restore the matching bundles from the same ZIP.
- **Colours appear pale** — Lower `EmissionMultiplier` in small steps. A gain of 1.1 is a useful comparison under strong tone mapping. Restart the game after editing.
- **Sound replacement ignored** — Check the filename, PCM format and folder against the README. The mod uses the built-in clip when it cannot load the replacement.

## Roll back

Close the game, move the complete 1.0.0 folder outside Mods and restore the previous folder, configuration, custom sounds and matching world backup. If you kept the previous ZIP, you can extract it directly into Mods and then restore your settings. Keep only one copy of the mod in Mods.

**English** | [Lietuvių](README_LT.md)

![Ore Monitor promotional artwork](images/banner.jpg)

# Ore Monitor for FortressCraft Phoenix

**Version 1.0.0 · GitHub Configurable Edition**

Project author — Ridas

**[Download 1.0.0 ZIP](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/download/v1.0.0/Ridas.OreMonitor-1.0.0.zip)** · [SHA-256](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/download/v1.0.0/SHA256SUMS.txt) · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866160640)

Mount an Ore Monitor on an exposed ore face to track the connected deposit. The device measures ore without extracting it or supplying power to nearby machines. It runs without an external power connection.

[Installation and upgrades](INSTALLATION.md) · [Release notes](RELEASE_NOTES.md) · [Support Ridas on Ko-fi](https://ko-fi.com/ridasprojects)

## Installation

The ZIP and Workshop editions share the same plugin and support custom settings and WAV files. Steam can replace local changes during updates.

Use one edition at a time. Subscribe on Steam Workshop or close the game, back up the world and extract the GitHub ZIP into the Mods folder. Put the files directly inside `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1` without a nested folder. Enable Ore Monitor in the mod list. Back up custom files before updates.

## Getting started

1. Unlock the recipe for 25 research points and 625 energy.
2. At a powered Manufacturing Plant, combine 1 Charged Lithium Coils, 10 Copper Wire, 3 Conductive PCB, 1 Power Core Discharger, 1 Copper Housing and 1 Power Storage Block. No additional module is required. Each batch produces one monitor.
3. Select the monitor in your hotbar, aim at an exposed ore face with room for the device and use Build. Scanning starts automatically.
4. To move it, dig the monitor itself and collect the returned item.

The English in-game handbook includes installation instructions and an indicator guide.

![Manufacturing recipe illustration](images/recipe.jpg)

Base production takes 10 seconds at a Manufacturing Plant or 100 seconds at a Company Manufacturing Plant. The banner and recipe card are promotional artwork.

## Reading the display

![Ore Monitor LED indicators](images/12_Multiple_Monitors.jpg)

*Promotional illustration. The red panel uses the artwork label “STOPPED”. In the game, a halt in extraction is shown as PAUSED in yellow. Red signals low or depleted ore.*

The animated LCD, four HDR indicators, environmental lighting and audible alerts track changes in extraction. The large number is the amount of ore remaining. **BASE** records the first completed scan. The percentage and segmented bar compare the remaining amount with BASE. **LOSS / MIN** measures the extraction rate. The time estimate uses that rate and the remaining quantity. Dashes indicate that reliable measurements are still unavailable.

| State | Indicator | Meaning |
|---|---|---|
| SCANNING | Flashing white | The monitor is collecting its initial readings. |
| ACTIVE | Pulsing green | Extraction has a measured rate. |
| PAUSED | Slowly pulsing yellow | Extraction has stopped. An infinity symbol indicates no current depletion. |
| RESUMING | Alternating white and green | Extraction has restarted and the measurements are settling. |
| LOW RESOURCE | Bright and dim red | At most 5% of BASE remains. |
| DEPLETED | Alternating white and red | The monitored deposit is empty. |

The LCD is clearest from the front. It begins dimming beyond 10 metres and switches off at 35 metres. The indicators remain visible. Nearby monitors share a limited number of environmental lights and audio channels.

## Configuration

Edit `config.ini` beside `mod.config` while the game is closed. Restart the game to load changes. Use a decimal point.

```ini
[Lighting]
RangeMultiplier=6.5
IntensityMultiplier=1.75

[LED]
EmissionMultiplier=4
```

| Setting | Accepted values | Effect |
|---|---|---|
| RangeMultiplier | 0.5–8 | Scales the 0.155 m light range. Visible reach also depends on the surface. |
| IntensityMultiplier | 0–4 | Scales light on the housing and surroundings. Zero disables local lights. |
| EmissionMultiplier | 0.25–4 | Controls the luminous lenses independently of local lights. |

Missing or invalid entries use their defaults. An existing 0.7.0 configuration with a gain of 1.1 remains valid. Higher gains increase brightness and can reduce colour saturation under some HDRP exposure settings. The yellow pulse limits its minimum gain to 1.1 while retaining the configured peak.

## Custom audio

Create an optional `Audio` folder beside `config.ini`. Supply any combination of the following files. Restart after changing them.

| Filename | Playback | Audible range |
|---|---|---|
| ZS_Active.wav | SCANNING, ACTIVE and RESUMING, continuous forward and reverse loop | 5 m |
| GS_Paused.wav | PAUSED, every 30 seconds | 20 m |
| RS_LowResource.wav | LOW RESOURCE, every 15 seconds | 20 m |
| BS_Depleted.wav | DEPLETED, every 5 seconds | 20 m |

Use 16-bit PCM RIFF WAV at 8,000–48,000 Hz, mono or stereo, 0.1–60 seconds, up to 12 MiB per file. Stereo is mixed to mono. A missing or invalid replacement leaves the corresponding built-in sound in use. Remove the replacement to restore the original.

## Compatibility and limitations

Ridas tested 1.0.0 in local Survival on Windows. Multiplayer and dedicated servers are unverified. At gain 4, 61 laboratory visual checks failed as bright colours and pulse phases became difficult to distinguish. Use the state label or lower the gain. A Unity memory allocation warning appeared at laboratory shutdown with both 0.7.0 and 1.0.0. Its cause and long-term effects are unknown.

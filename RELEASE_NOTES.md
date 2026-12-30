# Ore Monitor 1.0.0 release notes

**GitHub Configurable Edition** · 30 December 2026 · Author — Ridas

Ore Monitor tracks a connected ore deposit from a device mounted on its surface. The display combines live measurements with an animated ore ring, drill, clock and telemetry. Four illuminated strips and distance-sensitive audio signal changes in extraction.

## Upgrading from 0.7.0

Back up your world, configuration and optional audio files before replacing the mod. Follow [Installation](INSTALLATION.md). You can retain an existing configuration or use the supplied defaults. The game loader still uses the folder named `1`. No save conversion is required.

The new configuration uses a lens gain of **4**, a range multiplier of **6.5** and an environmental intensity multiplier of **1.75**. The yellow PAUSED pulse reaches its previous peak and dims further between peaks. At gains up to 1.1 its behaviour is unchanged.

## Rendering and compatibility

The target is local Survival on Windows using Unity 6000.2.7f2, HDRP and Direct3D 12. Bloom, exposure and tone mapping depend on the player's graphics settings. At gain 4, bright colours can appear very pale or nearly white. Try a lower gain such as 1.1 if colour separation is more important. The mod does not change global graphics settings.

Ridas tested 1.0.0 in local Survival on Windows. Multiplayer and dedicated servers are unverified. At gain 4, 61 laboratory visual checks failed as bright colours and pulse phases became difficult to distinguish. Use the state label or lower the gain. A Unity memory allocation warning appeared at laboratory shutdown with both 0.7.0 and 1.0.0. Its cause and long-term effects are unknown.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866160640) · [Download ZIP](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/download/v1.0.0/Ridas.OreMonitor-1.0.0.zip)

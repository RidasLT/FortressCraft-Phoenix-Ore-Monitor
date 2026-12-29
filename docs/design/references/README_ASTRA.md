# ORE MONITOR — APPROVED D3 AND G1 LCD ASSETS
Stage V / v0.5.0 — Codex Astra

The owner has approved both supplied flat 2D icons. This clarification supersedes earlier concept art and the requirement to obtain a new design approval for D3/G1. Do not redesign them. Preserve the existing LCD layout and actual game ore icons. Other Stage V requirements remain unchanged.

## D3 — Ore analysis ring
- Runtime source: D3/D3_Ring_Transparent.png (512 x 512 RGBA).
- Rotate the entire ring layer smoothly clockwise around its center; keep the actual game ore icon underneath static and centered. Never insert the earlier brown/orange placeholder. Maintain aspect ratio and clear space around the ore icon.
- The outer segmented ring and inner dashed ring move together. Use a continuous rotation rather than a frame sequence. Preview speed: one revolution per 6 seconds. Preserve approved state logic and screen sleep behavior; do not invent new state semantics.
- D3/D3_Rotation_Preview.gif and D3/D3_Preview.html are visual references, not runtime dependencies.

## G1 — Extraction drill
- Runtime source: G1/G1_Drill_2D_SpriteSheet.png (512 x 768 RGBA; 4 columns x 4 rows; 16 frames, each 128 x 192; row-major order, left to right then top to bottom).
- Play frames 0–15 in a continuous loop at 60 ms per frame (960 ms per cycle), matching the provided GIF/SVG. The outer frame and supports remain fixed; only the internal diagonal stripes move to simulate drill rotation. Do not rotate the entire icon or create a 3D model.
- Animate when actual ore extraction occurs, including intermittent extraction during RESUMING or LOW RESOURCE. Freeze when no extraction occurs (including PAUSED, SCANNING and DEPLETED); do not use state alone as proof of mining. Preserve the existing telemetry and warning logic.
- G1/G1_Drill_2D_Static.png is the idle/reference pose. G1/G1_Drill_2D_Preview.gif and G1/G1_Drill_2D_Animated.svg are motion references. Do not depend on native animated SVG support in Unity.

## Integration
Both are flat cyan industrial 2D LCD assets. Keep transparency, proportions, colors and approved shapes. Avoid 3D textures, shading, excessive bloom and unnecessary material allocations. Fit in existing icon slots without covering text. Use the actual existing LCD rendering pipeline, stop unnecessary animation work when the screen is asleep, and validate multiple independent devices. Store this reference package in docs/design/references; include only runtime assets needed by the mod. Provide actual screenshots and motion evidence in the Stage V report. No Steam Workshop work or separate Developer edition.

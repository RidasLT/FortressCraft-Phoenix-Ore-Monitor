# Stage V · patvirtintas būsimas vaizdo dizainas

Rido užduoties 20 skyriaus tekstas. Atskiras būsimas etapas. IV etape tai neįgyvendinta, išskyrus LED animaciją (V.7 ir 21.7): Ridas ją perkėlė į IV.R3, ji veikia nuo 0.4.0-dev.4. Naujausi sprendimai surašyti [paskutiniame skyriuje](#2026-12-28--ivr3-owner-decisions).

### V.1 — D3 segmented analysis ring

A segmented animated analysis ring surrounding the static mineral cube icon.

Requirements:

- The ore cube itself does not rotate.
- The ring provides a subtle technical analysis animation.
- Its state-dependent behavior must remain logically meaningful.
- Do not introduce fake resource measurements.

### V.2 — G1 rotating drill

Replace the existing pickaxe graphic with the approved G1 drill animation.

The drill body remains in place while its helical spiral visually rotates.

Do not use a circular rotating drill-head icon.

The owner selected G1 because the display already contains other circular animations.

The drill should animate when actual extraction occurs and stop when extraction stops.

### V.3 — Animated clock

A small clock icon with an animated hand.

Its motion represents active time estimation.

Do not animate the numerical remaining-time value artificially.

### V.4 — Telemetry animation

A small vertical-segment activity indicator.

Use a subtle sequential animation.

Its motion must not be presented as an actual measured graph unless corresponding data exists.

### V.5 — Static resource information

The following elements must not have decorative animation:

- Remaining resource quantity.
- Initial resource quantity.
- Remaining percentage.
- Resource progress bar.

These elements change only in response to actual resource data.

### V.6 — Display startup animation

A brief, subtle startup or scanning animation when the monitor is initialized.

Preserve readability.

Do not repeatedly restart the animation during normal data refresh.

### V.7 — LED animation

> **Done in IV.R3 (0.4.0-dev.4).** This first list is history. The final states and timings are in 23.1.

Owner-approved states:

- GREEN: gentle pulsation.
- YELLOW: slow pulsation.
- RED: faster warning blinking.
- WHITE: steady illumination.

Synchronize all four LED strips.

Exact animation timing will be tuned later.

### V.8 — Physically logical surrounding illumination

The owner selected **Rectangle Area Light** as the preferred first technical prototype.

The preferred configuration is four rectangular HDRP lights corresponding to the four elongated LED strips.

Visual requirements:

- Each light corresponds to the actual LED strip length.
- Light originates from the corresponding physical LED position.
- Light spreads outward across the supporting ore surface.
- Illumination gradually widens and fades.
- Strongest illumination remains near the device.
- Approximate visible illumination extends 5–10 cm beyond the casing.
- All four sides are illuminated.
- No excessive circular hotspots.
- No visible artificial light cones in the air.
- No decorative colored plane pretending to be real lighting.
- Synchronize illumination color and intensity with the LED state.
- Support all six mounting orientations.

When supporting ore is removed, disable the additional support illumination.

The LED indicators and monitor remain operational.

### V.9 — Distance-dependent surrounding illumination

> **Distance changed in IV.R3.** The display now ends at 35 m. See the proposal in 23.3.

The surrounding illumination must fade over the same distance interval as the existing information display.

- 0–10 m: normal state-dependent intensity.
- 10–40 m: smooth gradual intensity reduction.
- At 40 m and beyond: zero additional illumination.
- Disable unnecessary light processing when fully faded.
- Restore intensity smoothly when approaching.

The distance multiplier must combine correctly with the operational-state pulse or blink animation.

Preserve the visibility of the LED status strips independently from the additional surface lights.

Do not assume that the information display's blur shader must be applied to the lights.

Reuse a compatible distance calculation where appropriate.

### V.10 — Global Illumination and Ray Tracing compatibility

The surrounding illumination should function independently using standard game HDRP rendering.

Investigate compatibility with:

- The owner's FortressCraft Phoenix Global Illumination mod.
- Standard HDRP lighting.
- Screen Space Global Illumination.
- Ray-Traced Global Illumination.
- Ray-Traced Reflections.
- The independent FortressCraft Phoenix RTX Research project.

Do not claim hardware Ray Tracing is active in the actual game unless verified.

The monitor must not require either graphics mod to function.

Investigate original game lighting implementations used by:

- Mining machines.
- Robots.
- Glowing mushrooms.
- Glowing plants.

The owner has observed colored light on surrounding blocks from native objects.

Determine how those effects are implemented.

Rectangle Area Light is the preferred candidate, but actual runtime compatibility and performance remain unverified.

Evaluate lighting with Global Illumination enabled and disabled.

Investigate:

- Double lighting.
- Excessive brightness.
- Temporal ghosting.
- Flickering.
- Light limits.
- Performance with up to 100 monitors.
- Ray Tracing participation where supported.

For initial future lighting experiments, disable shadow casting unless a justified visual or technical requirement establishes otherwise.

Do not silently replace the owner's preferred lighting design with a different solution.

Report technical or performance blockers before selecting an alternative.

### V.11 — Animation performance

Use efficient shared textures, lightweight shader animation or appropriate 2D rendering.

Avoid separate 3D cameras or expensive rendering passes per monitor.

Reduce or suspend unnecessary distant animations.

Do not compromise the verified monitoring functionality for decorative effects.

Record all these requirements for the future Stage V.

Do not begin Stage V implementation.

## 2026-12-28 · IV.R1 owner decisions for Stage V

Design record only. The ten sections below preserve the approved IV.R1 wording. No Stage V implementation has begun. The owner subsequently approved a narrow IV.R1 presentation change to §21.5. Only a changed, verified reading may trigger a short fade between glyph sets and a smooth bar change lasting about 150 ms. Unchanged fields remain still. Never tween numeric values. SCANNING, PAUSED and DEPLETED are immediate. Suspend transitions at 40 m (35 m since IV.R3). This does not authorize decorative animation of resource information.

### 21.1 — D3 segmented analysis ring

- Static custom ore cube.
- Animated segmented ring surrounding the cube.
- Moving analysis marker.
- Subtle industrial appearance.
- No rotation of the ore cube itself.

### 21.2 — G1 animated drill

Replace the pickaxe graphics with the approved G1 drill design.

- Drill body remains stationary.
- Helical drill spiral visually rotates.
- Animation operates during actual extraction.
- Animation stops when extraction stops.
- Do not substitute a circular rotating drill-head icon.

### 21.3 — Animated clock

- Small clock with a moving hand.
- Animation represents valid ongoing extraction-time estimation.
- Stop animation when extraction stops or the estimate becomes unavailable.

### 21.4 — Telemetry

- Small sequentially animated vertical segments.
- Subtle data-activity indication.
- Do not present decorative telemetry as a measured resource graph.

### 21.5 — Static resource information

No decorative animation of:

- Resource quantities.
- BASE quantity.
- Percentages.
- Resource progress bar.

These change only according to actual data.

### 21.6 — Startup screen animation

A brief scanning or initialization animation integrated into the existing screen layout.

Do not restart it during ordinary numeric updates.

### 21.7 — Final LED animation design

> **Done in IV.R3 (0.4.0-dev.4).** DEPLETED changed from steady white to white and red, 250 ms each. See 23.1.

| State | Animation | Initial timing |
|---|---|---|
| SCANNING | White ON/OFF blinking | 1 s ON / 1 s OFF |
| ACTIVE | Gentle green breathing | 3 s cycle |
| PAUSED | Slow yellow breathing | 5 s cycle |
| LOW RESOURCE | Faster red blinking | 1.2 s cycle |
| DEPLETED | Steady white | No animation |

The SCANNING timing is explicitly fixed by the owner.

The other timings are initial visual tuning values within previously discussed ranges:

- ACTIVE: 2.5–3.5 seconds.
- PAUSED: 4–6 seconds.
- LOW RESOURCE: 1–1.5 seconds.

Preserve all four LED strips in synchronization.

### 21.8 — Rectangle Area Light illumination

The owner selected Rectangle Area Light as the preferred technical candidate.

Future intended arrangement:

- Four rectangular HDRP lights.
- One light corresponding to each elongated LED strip.
- Light-source dimensions aligned with the actual strip geometry.
- Light strongest near the device.
- Light gradually widens and fades across the supporting ore surface.
- Approximate visible reach: 5–10 cm beyond the casing.
- Illumination around all four sides.
- Correct orientation on all six mounting faces.
- No excessive circular hotspots.
- No visible artificial cones.
- No decorative colored surface pretending to be real lighting.

Synchronize light color and intensity with the corresponding LED state.

Disable additional support-surface illumination when the supporting ore is removed.

Rectangle Area Light runtime compatibility and performance remain unverified.

### 21.9 — Distance-dependent surrounding illumination

> **Distance changed in IV.R3.** 35 m instead of 40 m, see the proposal in 23.3.

Future additional surface illumination must follow the existing display distance interval:

- 0–10 m: normal intensity.
- 10–40 m: smooth reduction.
- 40 m and beyond: zero additional illumination.

Combine distance attenuation with the LED pulse or blink multiplier.

Disable unnecessary light processing when fully faded.

Restore illumination smoothly when approaching.

Preserve independent visibility of the LED status strips.

### 21.10 — Global Illumination and Ray Tracing

Future lighting must operate independently of other mods.

Investigate compatibility with:

- Standard HDRP rendering.
- FortressCraft Phoenix Global Illumination.
- Screen Space Global Illumination.
- Ray-Traced Global Illumination.
- Ray-Traced Reflections.
- FortressCraft Phoenix RTX Research.

Investigate original game lighting used by miners, robots, glowing mushrooms and plants.

The owner has observed native colored light illuminating nearby blocks.

Do not assume these native effects use any particular lighting mechanism before examining them.

Future tests must investigate:

- Actual light compatibility.
- Light-source limits.
- Double illumination.
- Temporal ghosting.
- Flickering.
- GPU performance.
- Behaviour with 1–100 monitors.

Initially test without shadow casting.

Do not silently substitute another lighting design if Rectangle Area Light encounters technical limitations.

Report the evidence first.

Do not modify any external graphics mod.

## 2026-12-28 · IV.R3 owner decisions

Design record. Section 23.1 is implemented in 0.4.0-dev.4. Everything else below is a plan. No Stage V or Stage VI implementation has begun.

### 23.1 — LED animation system, moved from Stage V to IV.R3

| State | Colour | Timing | Light |
|---|---|---|---|
| SCANNING | White | 1000 ms ON, 1000 ms OFF, starts with ON | 0–100 % |
| ACTIVE | Green | 3000 ms cycle, smooth breathing | 40–100 % |
| PAUSED | Yellow | 5000 ms cycle, smooth breathing | 40–100 % |
| LOW RESOURCE | Red | 600 ms ON, 600 ms OFF | 0–100 % |
| DEPLETED | White and red | 250 ms white, 250 ms red, no dark phase | 100 % |

- All four strips are synchronized. Monitors in the same breathing state breathe in step.
- The animation runs on real time. The display refresh, the display fade and sleep have no part in it.
- 40 % means 40 % of the light that leaves the player's screen, not 40 % emission. The tone curve of the game compresses bright light: 40 % emission would still show 68 % of the light and look almost steady. The emission factor at the darkest moment is 0.18.
- LED emission is 5.0 times the reference value of dev.3. The full factor is reached on the centre line of a strip and falls to 1.0 on its rim, because a flat 5.0 turns green and yellow pale. The owner's live test decides on both.

### 23.2 — What remains in Stage V

- D3 segmented ring around a static ore cube (V.1, 21.1).
- G1 animated drill (V.2, 21.2).
- Animated clock (V.3, 21.3).
- Sequential telemetry (V.4, 21.4).
- Startup screen animation (V.6, 21.6).
- Four Rectangle Area Lights (V.8, 21.8).
- Distance-dependent environmental illumination (V.9, 21.9, 23.3).
- HDRP and Global Illumination compatibility, Ray Tracing compatibility investigation (V.10, 21.10).

### 23.3 — Illumination distance, proposal

Proposed so that the surface illumination ends together with the display. Subject to Stage V approval.

- 0–10 m: normal intensity.
- 10–35 m: smooth reduction.
- 35 m and beyond: zero additional illumination, light components disabled.

Multiply the distance factor by the brightness of the LED animation, so that light and strips pulse together. The strips themselves stay visible at every distance.

Known from IV.R3: the display fades with the square of the remaining distance share, because the tone curve hides a straight fade. The same check in the natural view of the player is needed for the lights.

### 23.4 — Stage VI configuration architecture, documentation only

Not part of IV.R3 and not started.

- External `Audio` folder with WAV files that the user can replace.
- Built-in default audio as fallback when a file is missing or invalid, subject to licensing. The licence of the current sounds is not confirmed.
- `config.ini`, generated automatically when it is missing.
- Configurable: volume of every state, LED emission, animation timings, distances.
- Safe validation: every value has a permitted range. An invalid value falls back to its default and is reported in the log, never as a crash.
- User settings survive an update. An update adds new keys and never overwrites existing ones.
- Developer options are activated only by a separate `developer.cfg`, never by the user's `config.ini`.

All values that would become configurable are already in one place, `src/OreMonitorSettings.cs`.

---

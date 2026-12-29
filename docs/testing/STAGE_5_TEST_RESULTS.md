# Automated results · 0.5.0 · run "zip"

Plugin SHA-256 FFACBDB4EFEF850C8322302D4F761BEFF305197C042E56A124FAFB21D2CF2D75. Every suite of scripts/V/suites.psd1, as its log reports it. Written by scripts/V/results.py.

Total: 42 suites, 1019 checks passed, 0 failed.

| Suite | Passed | Failed | Ran on | Log |
|---|---:|---:|---|---|
| support: | 24 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/support-zip.log |
| angle: | 32 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/angle-zip.log |
| motion: | 26 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/motion-zip.log |
| core: | 342 | 0 | outside the lab player, plugin file FFACBDB4EFEF | logs/V/core-zip.log |
| native: | 81 | 0 | outside the lab player, plugin file FFACBDB4EFEF | logs/V/native-zip.log |
| scene:start | 12 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-start-zip.log |
| scene:crowd | 5 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-crowd-zip.log |
| scene:walk | 11 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-walk-zip.log |
| scene:trip | 16 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-trip-zip.log |
| scene:vast | 12 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-vast-zip.log |
| scene:giants | 8 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-giants-zip.log |
| scene:lamps | 23 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-lamps-zip.log |
| range: | 45 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/range-zip.log |
| field: | 40 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/field-zip.log |
| led:off | 13 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/led-off-zip.log |
| led:paths | 15 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/led-paths-zip.log |
| led:side+away | 6 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/led-side-away-zip.log |
| scene:lampsclassic | 23 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/scene-lampsclassic-zip.log |
| view:std+classic | 15 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/view-std-classic-zip.log |
| view:own | 8 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/view-own-zip.log |
| view:zoom+ownzoom | 15 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/view-zoom-ownzoom-zip.log |
| fade: | 7 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/fade-zip.log |
| same: | 19 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/same-zip.log |
| mount: | 4 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/mount-zip.log |
| audio:scene | 17 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-scene-zip.log |
| audio:loop | 18 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-loop-zip.log |
| audio:curve | 14 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-curve-zip.log |
| audio:signals | 10 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-signals-zip.log |
| audio:crowd | 16 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-crowd-zip.log |
| audio:rivals | 7 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/audio-rivals-zip.log |
| far: | 3 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/far-zip.log |
| glow:colours | 56 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/glow-colours-zip.log |
| glow:compare | 4 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/glow-compare-zip.log |
| leak: | 9 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/leak-zip.log |
| matrix: | 16 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/matrix-zip.log |
| perf: | 5 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/perf-zip.log |
| perf:scene | 9 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/perf-scene-zip.log |
| perf:leds | 8 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/perf-leds-zip.log |
| perf:sound | 12 | 0 | lab player, plugin FFACBDB4EFEF | logs/V/perf-sound-zip.log |
| identity: | 1 | 0 | analysis of the recordings and pictures | logs/V/identity-zip.log |
| pingpong: | 1 | 0 | analysis of the recordings and pictures | logs/V/pingpong-zip.log |
| pixels: | 11 | 0 | analysis of the recordings and pictures | logs/V/pixels-zip.log |

## Mutants · run "v050"

scripts/V/mutants.py: one line of a copy of src/ is broken, built, and the suite that has to notice it runs against the bundle of the extracted ZIP. logs/V/mutants-v050.txt, logs/V/mutant-v050-*.log.

```
CAUGHT rate-not-required: scene start 6 passed, 6 failed, exit 1
    running machine: SCANNING until ACTIVE is complete  [10.02 s]
    machine not proven for 25 s: SCANNING until ACTIVE is complete  [25.02 s]
CAUGHT lamps-before-screen: scene crowd 3 passed, 2 failed, exit 1
    100 monitors: every start-up ends by itself, always with a complete reading  [33,5 s, torn 1405]
CAUGHT renderer-stays-on: scene walk no final count, exit 1
    walk: the information renderer is on below 35 m and off from 35 m, in every single picture
CAUGHT red-blinks-at-500-ms: scene lamps 22 passed, 1 failed, exit 1
    drawer LOW RESOURCE: red 600 ms, dark 600 ms  [largest deviation 100 ms, one picture is 17 ms]
CAUGHT breathing-down-to-60: scene lamps 21 passed, 2 failed, exit 1
    drawer ACTIVE: green, breathes between 40 and 100 % of its light in 3 s
    drawer PAUSED: yellow, breathes between 40 and 100 % of its light in 5 s
CAUGHT dark-phase-in-depleted: scene lamps 21 passed, 2 failed, exit 1
    drawer DEPLETED: no dark phase between white and red  [least light 0.00]
CAUGHT active-at-half-volume: audio curve 13 passed, 1 failed, exit 1
    ACTIVE: at 100 % the full clip reaches both ears  [-9.04 dB in each ear against the samples of the clip, -3.01 dB is a source straight ahead at full volume]
CAUGHT two-clips-swapped: audio scene 18 passed, 0 failed, identity FAIL, exit 0
    Paused                      0.0173              0.2381              0.8100              0.0777 WRONG
    LowResource                 0.0406              1.0000              0.1064              0.2609 WRONG
CAUGHT alarms-in-one-instant: audio crowd 9 passed, 7 failed, exit 1
    100 x PAUSED at once: one after the other, all within 1.5 s  [closest two starts 0.00 s]
    100 x LOW RESOURCE at once: one after the other, all within 1.5 s  [closest two starts 0.00 s]
    100 x DEPLETED at once: one after the other, all within 1.5 s  [closest two starts 0.00 s]
CAUGHT fade-too-weak: view std 7 passed, 1 failed, exit 1
    std: visibly dimmer at 15 m, clearly at 20 m, faint at 30 m  [15 m 90 %, 20 m 71 %, 25 m 53 %, 30 m 31 %, 34 m 10 %]
CAUGHT rate-lost-after-a-trip: scene trip 14 passed, 2 failed, exit 1
    five minutes away: ACTIVE with rate and time within 1.5 s, never a wrong rate  [31.53 s, 24/min]
    gone and back at once: ACTIVE with rate and time within 1.5 s, never a wrong rate  [31.53 s, 24/min]
CAUGHT old-rate-not-verified: core  339 passed, 3 failed, exit 3
    SLEEP a second machine joined meanwhile: the old rate is not repeated, the new one is measured
CAUGHT no-sleep-from-35-m: core  308 passed, 34 failed, exit 34
    inclusive ranges
CAUGHT pause-counts-as-work: core  338 passed, 4 failed, exit 4
    PAUSE 5 s in the menu: still ACTIVE with the same rate and a time, during it and after it
    PAUSE 60 s in the menu: still ACTIVE with the same rate and a time, during it and after it
    PAUSE 600 s in the menu: still ACTIVE with the same rate and a time, during it and after it
CAUGHT white-lamps-while-a-large-deposit-is-read: scene giants 6 passed, 2 failed, exit 1
    4 x 60000 cubes, back from 80 m: the lamps keep their state all the time  [396 frames, first Scanning/White instead of Paused after 3.02 s]
    4 x 60000 cubes, model built again: the lamps keep their state all the time  [411 frames, first Scanning/White instead of Paused after 3.00 s]
CAUGHT dark-lamps-while-a-saved-deposit-is-read: scene giants 7 passed, 1 failed, exit 1
    4 x 60000 cubes, model built again: the lamps keep their state all the time  [404 frames, first Neutral/Dark instead of Paused after 3.00 s]
CAUGHT machines-unwatched-during-a-long-pass: core  336 passed, 6 failed, exit 6
    VAST 1 x 60000 cubes at 15 fps: a stop is seen within 1.1 s, a restart within 2.2 s
    VAST 2 x 60000 cubes at 30 fps: a stop is seen within 1.1 s, a restart within 2.2 s
    VAST 4 x 60000 cubes at 60 fps: a stop is seen within 1.1 s, a restart within 2.2 s
CAUGHT long-pass-counts-as-silence: core  340 passed, 2 failed, exit 2
    VAST 1 x 60000 cubes at 15 fps: becomes ACTIVE with everything and stays so
    VAST 1 x 60000 cubes at 15 fps: after a sleep true amount and BASE, the machine proven within 2.2 s after it
CAUGHT rate-needs-exactly-30-s: core  334 passed, 8 failed, exit 8
    a picture that stands still for up to 1.5 s: every displayed rate is within 3 % of the true rate
    one cut every 29.7 s, one machine: every displayed rate is within 3 % of the true rate, 10 % beyond 20 m where the deposit is read every 5 s, none later than 75 s
    one cut every 29.7 s, two machines 5.5 s apart: every displayed rate is within 3 % of the true rate, 10 % beyond 20 m where the deposit is read every 5 s, none later than 75 s
CAUGHT no-drift-after-hours: core  341 passed, 1 failed, exit 1
    SLEEP one cut every 29.88 s, away 14400 s: rate and time are back within 2.5 s
CAUGHT clock-waits-for-the-picture: core  341 passed, 1 failed, exit 1
    the measurement runs on real time, which a stalled picture does not hold up
CAUGHT stalled-picture-counts-as-silence: core  339 passed, 3 failed, exit 3
    BUSY picture stands still for 20 s, 1 cubes: ACTIVE with its rate all the time
    BUSY picture stands still for 6 s, 3000 cubes: ACTIVE with its rate all the time
    BUSY picture stands still for 20 s, 3000 cubes: ACTIVE with its rate all the time
CAUGHT emission-4-times: core  335 passed, 7 failed, exit 7
    LED White independent linear HDR 5x gain
    LED Green independent linear HDR 5x gain
    LED Yellow independent linear HDR 5x gain
CAUGHT resuming-shown-as-active: led paths 7 passed, 4 failed, exit 1
    standing, started, measured, stopped: SCANNING > PAUSED > RESUMING > ACTIVE > PAUSED, no other state in between  [SCANNING > PAUSED > ACTIVE > PAUSED]
CAUGHT resuming-green-breathes: led side 3 passed, 1 failed, exit 1
    side by side: RESUMING green stays steady while the ACTIVE monitor beside it breathes  [RESUMING varies 58.8 %, ACTIVE falls to 41 % of its light]
CAUGHT resuming-blinks-at-500-ms: scene lamps 22 passed, 1 failed, exit 1
    drawer RESUMING: white 250 ms, green 250 ms  [largest deviation 267 ms, one picture is 17 ms]
CAUGHT off-phase-glows-faintly: led off 8 passed, 5 failed, exit 1
    OFF SCANNING, plain: every OFF frame uses the dark lamp set, emission colour 0 and a black emission map on all four strips  [120 OFF frames of 240]
    OFF SCANNING, plain: no light at all on the lenses in any OFF frame, also in the very first one: no lens pixel above the black of the empty picture corner  [120 frames above, brightest 2.10E-003, black 2.86E-005, ON 5.325]
    OFF SCANNING, plain: no glow around the lenses in any OFF frame, nothing above the black of the empty picture corner  [120 frames above, brightest 2.10E-003]
CAUGHT forward-loop-instead-of-ping-pong: audio loop 17 passed, 1 failed, exit 1
    ACTIVE loop: the clip forward, then backward, every sample mirrored at the far end and at the start  [RF_Active, 720000 samples, 15.000 s, mirrored False]
CAUGHT empty-deposit-flashes-dark: led paths 11 passed, 4 failed, exit 1
    started, then all of it dug by hand: SCANNING > PAUSED > RESUMING > DEPLETED, no other state in between  [SCANNING > PAUSED > RESUMING > NEUTRAL > DEPLETED]
    working, then low, then empty: SCANNING > ACTIVE > LOW RESOURCE > DEPLETED, no other state in between  [SCANNING > ACTIVE > LOW RESOURCE > NEUTRAL > DEPLETED]
CAUGHT stop-confirmation-too-short: core  332 passed, 10 failed, exit 10
    VINTER 5 m: 120 s in RESUMING despite 7 s gaps, dashes and same audio
    VINTER 15 m: 120 s in RESUMING despite 7 s gaps, dashes and same audio
    VINTER 30 m: 120 s in RESUMING despite 7 s gaps, dashes and same audio
CAUGHT ring-turns-anticlockwise: motion  22 passed, 4 failed, exit 1
    GPU D3 ring turns clockwise at 60 degrees a second  [ACTIVE -6,0 deg fit 1,00; ACTIVE -6,0 deg fit 1,00; ACTIVE -6,0 deg fit 1,00; PAUSED -6,0 deg fit 1,00; PAUSED -6,0 deg fit 1,00; PAUSED -6,0 deg fit 1,00; ]
CAUGHT drill-turns-without-extraction: motion  24 passed, 2 failed, exit 1
    motion: G1 drill runs while extracting, stops with the extraction and runs again; the D3 ring keeps analysing in RESUMING  [ring/drill flags 1/1 -> 1/1 -> 1/1]
CAUGHT red-led-without-tone-blue: core  340 passed, 2 failed, exit 2
    LED red: dev.5 HDR emission (1.375, 0, 0.069) x5 on an exact #FF0000 lens, no green
RESULT 33 caught, 0 missed
```

BLOCKED, not run: memory (needs the development player, which opens a network port).

# V etapas · Našumas poromis · dev.5 ir 0.5.0

MATUOTA laboratorijos „release“ grotuvu, žaidimas nepaleistas. v2 – galutinis rc5 (tas pats plugin kaip ZIP), v1 – rc4 (tas pats kodas, LCD bundle dar su nereikalinga 10,7 MiB tekstūra). Išvados – STAGE_5_REPORT_LT.md 14 skyriuje. Lentelės sugeneruotos scripts/V/pairs.py.

## Matrix pairs "v2": 0.4.0-dev.5 against 0.5.0

MEASURED in the release lab player, 3840x2160, GPU Resident Drawer, the game grading. Mean of the runs of each version (order dev5, 0.5.0, 0.5.0, dev5).
cpu = Ore Monitor scene update on the main thread, sync = update + CPU and GPU rendering + 1 px readback (the whole frame).

| Monitors | Eye m | cpu mean µs dev5 | cpu mean µs 0.5.0 | sync median ms dev5 | sync median ms 0.5.0 | difference ms | sync p95 ms dev5 | sync p95 ms 0.5.0 | working set MB dev5 | working set MB 0.5.0 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 7 | 17.3 | 23.6 | 4.168 | 4.499 | +0.332 | 4.896 | 5.109 | 708 | 709 |
| 1 | 24 | 18.5 | 22.6 | 4.330 | 4.427 | +0.096 | 4.849 | 5.179 | 709 | 710 |
| 1 | 42 | 15.6 | 16.3 | 4.195 | 4.151 | -0.045 | 4.971 | 4.510 | 712 | 711 |
| 10 | 7 | 26.1 | 34.0 | 4.439 | 4.236 | -0.203 | 5.064 | 4.997 | 784 | 787 |
| 10 | 24 | 20.2 | 37.9 | 3.931 | 4.399 | +0.468 | 4.518 | 4.953 | 784 | 787 |
| 10 | 42 | 19.4 | 23.6 | 4.101 | 4.183 | +0.082 | 4.528 | 4.862 | 775 | 777 |
| 50 | 7 | 54.5 | 67.1 | 4.626 | 4.724 | +0.099 | 5.575 | 5.452 | 927 | 903 |
| 50 | 24 | 49.3 | 63.9 | 4.312 | 4.461 | +0.149 | 4.804 | 5.125 | 928 | 903 |
| 50 | 42 | 35.5 | 39.1 | 4.159 | 4.173 | +0.014 | 4.729 | 5.024 | 745 | 739 |
| 100 | 7 | 181.6 | 193.5 | 4.771 | 5.015 | +0.244 | 5.405 | 6.159 | 916 | 916 |
| 100 | 24 | 82.2 | 101.2 | 4.429 | 4.759 | +0.330 | 5.183 | 5.479 | 916 | 916 |
| 100 | 42 | 54.9 | 58.0 | 4.192 | 4.212 | +0.020 | 4.938 | 4.673 | 728 | 719 |

## Matrix pairs "v1": 0.4.0-dev.5 against 0.5.0

MEASURED in the release lab player, 3840x2160, GPU Resident Drawer, the game grading. Mean of the runs of each version (order dev5, 0.5.0, 0.5.0, dev5).
cpu = Ore Monitor scene update on the main thread, sync = update + CPU and GPU rendering + 1 px readback (the whole frame).

| Monitors | Eye m | cpu mean µs dev5 | cpu mean µs 0.5.0 | sync median ms dev5 | sync median ms 0.5.0 | difference ms | sync p95 ms dev5 | sync p95 ms 0.5.0 | working set MB dev5 | working set MB 0.5.0 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 7 | 15.4 | 21.0 | 4.215 | 4.357 | +0.142 | 4.763 | 4.835 | 708 | 706 |
| 1 | 24 | 15.4 | 18.0 | 4.202 | 4.175 | -0.026 | 4.804 | 4.644 | 709 | 707 |
| 1 | 42 | 12.7 | 13.1 | 4.058 | 3.926 | -0.132 | 4.920 | 4.303 | 711 | 710 |
| 10 | 7 | 20.8 | 32.6 | 4.261 | 4.539 | +0.278 | 4.723 | 5.074 | 778 | 789 |
| 10 | 24 | 23.9 | 37.0 | 4.349 | 4.505 | +0.156 | 4.915 | 5.054 | 777 | 789 |
| 10 | 42 | 18.3 | 19.8 | 4.222 | 4.064 | -0.158 | 4.858 | 4.537 | 768 | 785 |
| 50 | 7 | 53.0 | 55.6 | 4.620 | 4.492 | -0.128 | 5.601 | 5.024 | 875 | 898 |
| 50 | 24 | 51.2 | 58.1 | 4.473 | 4.434 | -0.039 | 5.159 | 5.177 | 875 | 898 |
| 50 | 42 | 37.9 | 33.8 | 4.342 | 4.000 | -0.342 | 4.851 | 4.494 | 742 | 744 |
| 100 | 7 | 180.3 | 183.2 | 4.674 | 5.031 | +0.357 | 5.679 | 5.547 | 912 | 920 |
| 100 | 24 | 77.4 | 86.0 | 4.297 | 4.679 | +0.382 | 5.005 | 5.167 | 912 | 920 |
| 100 | 42 | 53.0 | 51.5 | 4.140 | 4.253 | +0.113 | 4.767 | 4.823 | 730 | 732 |

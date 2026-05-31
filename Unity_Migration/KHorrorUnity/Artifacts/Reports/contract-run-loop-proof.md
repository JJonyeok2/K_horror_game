# Contract Run Loop Proof

## Source

- Branch: `codex/unity-migration-phase1`
- Commit: `0063d27`
- Scene: `Assets/Scenes/KHorror_Main.unity`
- Generated: `2026-05-31 19:31:30 UTC`

## Screenshots

| File | Label | Map | Day | Run Timer | Health | Cargo Preserved | Quota | Threat | Bytes |
| --- | --- | --- | ---: | --- | --- | ---: | --- | ---: | ---: |
| `01-van-contract-terminal.png` | Van terminal contract status | `BongoHub` | 1 | `SAFE` | `100 / 100` | 230 | `760 / 800` | 1 | 199132 |
| `02-estate-run-timer-warning.png` | Estate timer warning | `JonggaEstate` | 1 | `00:40 WARNING` | `100 / 100` | 230 | `760 / 800` | 1 | 871449 |
| `03-timeout-threat-escalation.png` | Timeout maximum threat escalation | `JonggaEstate` | 1 | `00:00 TIMEOUT` | `100 / 100` | 230 | `760 / 800` | 5 | 1460557 |
| `04-player-downed-feedback.png` | Player downed run failure | `JonggaEstate` | 1 | `00:00 TIMEOUT` | `0 / 100` | 230 | `760 / 800` | 5 | 1528166 |
| `05-return-hub-cargo-preserved.png` | Return hub cargo preserved | `BongoHub` | 1 | `SAFE` | `100 / 100` | 230 | `760 / 800` | 5 | 339056 |

## Run State Summary

- Day: `1`
- Run Timer: `00:00 TIMEOUT`
- Health: `0 / 100`
- Cargo Preserved: `230`
- Quota: `760 / 800`
- Active Threat Actors: `4`
- Proof loop: `under quota -> warning timer -> timeout -> downed -> hub recovery with cargo preserved`

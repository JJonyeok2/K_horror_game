# Encounter Navigation Pressure Proof

## Source

- Branch: `codex/unity-migration-phase1`
- Commit: `f66768f`
- Scene: `Assets/Scenes/KHorror_Main.unity`
- Generated: `2026-05-31 22:15:33 UTC`

## Screenshots

| File | Label | Bytes |
| --- | --- | ---: |
| `01-shrine-theft-grace.png` | Shrine theft grace window | 1379060 |
| `02-ghost-behind-paper-door.png` | Ghost delayed behind sealed paper door | 1248842 |
| `03-dokkaebi-forest-block.png` | Dokkaebi blocks forest extraction | 431005 |
| `04-extraction-return-route.png` | Cargo extraction route choice | 1171439 |

## Route Pressure State

- Cargo Value: `760`
- Route Choice: `seal paper door -> take rear hanok route -> sprint forest extraction`
- Proof loop: `shrine theft grace -> ghost behind sealed paper door -> rear hanok intercept -> dokkaebi forest block -> bongo extraction`

| Cue | Threat | Source | Target | Intent | Phase | Readable Cue |
| --- | --- | --- | --- | --- | --- | --- |
| `route_pressure_cue` | `environment` | `shrine_altar` | `` | `Stalk` | `ShrineGrace` | shrine_grace_window |
| `behind_sealed_paper_door` | `ghost` | `main_house_entry` | `main_house_paper_door` | `BlockedBySeal` | `Approach` | sealed paper door blocks the ghost |
| `route_pressure_spawn_ghost` | `ghost` | `rear_hanok_gate_third` | `` | `Intercept` | `ShrineEscape` | route_segment_pressure |
| `forest_dokkaebi_lure` | `dokkaebi` | `forest_approach` | `forest_jangseung` | `Lure` | `Approach` | forest dokkaebi pressure near Jangseung warning bend |
| `forest_dokkaebi_block` | `dokkaebi` | `forest_jangseung` | `front_gate_choke` | `BlockRoute` | `Approach` | forest dokkaebi pressure near Front gate choke |

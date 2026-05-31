# Design Document

## 개요

이 스펙은 실제 플레이 화면과 입력 루프를 증명하는 QA/플레이 하네스를 추가한다. 기존 `PlayModeFlowSmokeTests`는 실제 씬을 사용하지만, 주요 흐름을 직접 `Interact`, `Teleport`, `CompleteBongoTravel` 호출로 단축한다. 새 하네스는 `UnityPlayerController`의 입력/이동 경로를 테스트 가능한 방식으로 구동하고, HUD가 포함된 1인칭 스크린샷과 런 리포트를 생성한다.

## 구조

### PlayerDrivenRunHarness

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Tests/PlayMode/Support/PlayerDrivenRunHarness.cs`

- PlayMode 테스트 전용 helper로 둔다.
- `KHorror_Main` 씬에서 플레이어, 카메라, 인터랙터, HUD, 게임 루프, 주요 interactable을 찾는다.
- 이동은 `CharacterController.Move` 또는 `UnityPlayerController`의 테스트 진입점으로 수행한다.
- 입력을 직접 `InputSystem.QueueStateEvent`로 주입하기 어렵거나 불안정한 부분은 `UnityPlayerController`에 테스트 전용 public method를 작게 추가해 실제 movement/drop 로직을 공유한다.
- 금지: 주요 route를 `Teleport`로 건너뛰는 방식.
- 허용: travel animation을 기다리지 않기 위한 `CompleteBongoTravel`, 위협 grace 시간을 줄이기 위한 `ThreatGate.Tick`.

### UnityPlayerController 테스트 진입점

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Player/UnityPlayerController.cs`

- 기존 런타임 동작을 깨지 않고 테스트에서만 deterministic 입력을 넣을 수 있는 작은 진입점을 추가한다.
- 후보 API:
  - `ManualMoveForTest(Vector2 moveInput, bool sprintHeld, bool jumpPressed, float deltaSeconds)`
  - 내부에서는 기존 `UpdateMovement`와 같은 stamina/gravity/jump 경로를 재사용한다.
- 기존 Input System action path는 유지한다.

### PlayerDrivenRunProofCapture

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Editor/KHorrorPlayerDrivenRunProofCapture.cs`

- 메뉴: `Tools/K Horror Migration/Capture Player Driven Run Proof`
- 실제 `KHorror_Main.unity`를 열고 PlayMode 없이도 deterministic camera snapshots를 찍는 보조 캡처가 아니라, PlayMode 테스트가 만든 state report를 시각 증빙으로 저장하는 쪽을 우선한다.
- 산출물:
  - `Artifacts/Screenshots/player-driven-run/01-van-terminal-hud.png`
  - `02-forest-run-stamina.png`
  - `03-front-gate-prompt.png`
  - `04-shrine-held-relic-threat.png`
  - `05-ghost-pressure-damage.png`
  - `06-return-van-cargo-settle.png`
  - `Artifacts/Reports/player-driven-run-proof.md`

### PlayerDrivenRunProofTests

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Tests/PlayMode/PlayerDrivenRunProofTests.cs`

- Task 1: RED로 harness type/API와 player movement evidence를 요구한다.
- Task 2: 봉고 -> 숲길 -> 대문 -> 본채 후방 -> 신당 checkpoint 이동을 증명한다.
- Task 3: 신당 탈취 -> 복수 귀신 -> 피격 -> 귀환 봉고 적재 -> 허브 정산을 증명한다.
- Task 4: 스크린샷/리포트 파일이 생성되고 HUD/위협/화물 상태 metadata가 기록되는지 검증한다.

## 검증 전략

- RED/GREEN은 각 Task 단위로 수행한다.
- 빠른 대상 테스트:
  - `PlayerDrivenRunProofTests.PlayerControllerManualInputMovesSprintsAndJumps`
  - `PlayerDrivenRunProofTests.PlayerDrivenRouteReachesGateAndShrineCheckpoints`
  - `PlayerDrivenRunProofTests.PlayerDrivenThreatCargoAndSettlementLoopCompletes`
  - `PlayerDrivenRunProofTests.PlayerDrivenRunCaptureWritesHudScreenshotsAndReport`
- 최종 회귀:
  - 전체 EditMode
  - 전체 PlayMode
  - `git diff --check`

## 리스크와 대응

- 완전한 Input System event 주입은 batchmode에서 불안정할 수 있다. 대신 테스트용 manual input method를 추가하되, 실제 movement/stamina/gravity/drop 로직을 공유해서 게임 코드와 증빙이 갈라지지 않게 한다.
- 1분 이상 실제 route를 걷는 테스트는 느릴 수 있다. 내부 증빙에서는 deterministic waypoint driving을 사용하고, 각 checkpoint마다 바닥/충돌/프롬프트/HUD를 검증한다.
- 스크린샷이 너무 어둡거나 HUD가 보이지 않을 수 있다. 캡처 시 플레이어 카메라/HUD를 그대로 쓰되, 테스트 리포트에 평균 밝기와 PNG 크기를 기록해 회귀를 감지한다.

## 비범위

- Godot `.gd`, `.tscn`, `project.godot` 수정은 하지 않는다.
- 상용 퀄리티 아트 에셋 추가는 이 스펙 범위가 아니다.
- 최종 빌드 패키징은 이 스펙 범위가 아니다.
- 사용자의 수동 Unity 플레이 테스트를 요구하지 않는다.

# Design Document

## 개요

이 스펙은 새 게임 시스템을 크게 늘리기보다, 실제 Unity 씬에서 이미 구현된 흐름이 플레이어 화면과 런타임 상태로 증명되도록 내부 QA 레일을 강화한다. 핵심은 `KHorror_Main.unity`를 열고, 실제 씬 오브젝트를 대상으로 스크린샷과 PlayMode 테스트를 생성하는 것이다.

## 구조

### RealScenePlayflowProofTests

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Tests/EditMode/RealScenePlayflowProofTests.cs`

- 실제 `KHorror_Main.unity`를 연다.
- 새 캡처 유틸리티가 생성한 PNG와 리포트가 존재하는지 확인한다.
- 각 스크린샷 파일 크기와 리포트 내용을 검증한다.
- 촬영 기준 오브젝트가 누락되면 테스트가 실패하도록 한다.

### KHorrorRealSceneProofCapture

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Editor/KHorrorRealSceneProofCapture.cs`

- `Tools/K Horror Migration/Capture Real Scene Playflow Proof` 메뉴를 제공한다.
- 실제 씬을 열고 카메라/조명을 임시로 배치해 다음 컷을 촬영한다.
- 컷 목록:
  - `01-bongo-terminal.png`
  - `02-forest-approach.png`
  - `03-front-gate.png`
  - `04-courtyard-main-house.png`
  - `05-shrine-threat.png`
  - `06-cargo-settlement.png`
- `Artifacts/Reports/real-scene-playflow-proof.md`에 파일명, 크기, 기준 오브젝트, 커밋 SHA를 기록한다.

### PlayModeFlowSmokeTests 보강

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Tests/PlayMode/PlayModeFlowSmokeTests.cs`

- 기존 테스트는 유지하되, 새 테스트를 추가해 실제 상호작용 프롬프트와 손 오브젝트, 화물 재픽업, 허브 단말기 정산 피드백을 더 직접적으로 검증한다.
- `PlayerInteractor`는 private `Update`를 reflection으로 호출하거나 카메라를 대상 방향으로 맞춘 뒤 한 프레임 기다려 프롬프트를 읽는다.
- 경로 전체를 물리 이동으로 60초 걷게 만드는 테스트는 느리고 불안정하므로, 위치 전환은 `Teleport`와 실제 interactable 호출을 섞어 사용한다. 대신 각 주요 위치에서 바닥/프롬프트/오브젝트를 검증한다.

### RuntimeThreatSpawner 최고 단계 보강

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Threat/RuntimeThreatSpawner.cs`

- 현재 `EvaluateThreats`는 호출 1회당 actor 하나만 활성화한다. 최고 단계에서 한 번 평가해도 플레이어가 체감하기 어렵다.
- 신당 최고 가치 아이템 후 grace가 끝난 상태에서는 `ThreatStageProfile.MaxActiveThreats` 예산에 맞춰 여러 번 평가하거나, 내부 보강 메서드가 남은 actor를 활성화한다.
- 기존 territory 규칙은 유지한다. 귀신은 고택 내부, 도깨비는 숲 영역에만 둔다.

## 검증

- Task 1 RED: 실제 씬 캡처 테스트를 먼저 추가하고, 캡처 유틸리티가 없어서 실패하는 것을 확인한다.
- Task 1 GREEN: 캡처 유틸리티와 리포트를 구현하고 EditMode 대상 테스트를 통과시킨다.
- Task 2 RED/GREEN: PlayMode 테스트를 추가해 프롬프트, 손 오브젝트, cargo hold, 정산 피드백을 검증한다.
- Task 3 RED/GREEN: 최고 단계 복수 위협 활성화 테스트를 추가하고 `RuntimeThreatSpawner`를 보강한다.
- 최종: 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.

## 비범위

- Godot `.gd`, `.tscn`, `project.godot`는 수정하지 않는다.
- 실제 상용 아트 에셋 교체는 이 스펙의 범위가 아니다.
- 최종 빌드 패키징은 이 스펙의 범위가 아니다.

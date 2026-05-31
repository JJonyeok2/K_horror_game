# Design Document

## 개요

이 스펙은 한국형 기믹을 “장식/샘플”에서 “런 의사결정”으로 끌어올린다. 플레이어는 아이템을 줍기 전에 가치와 위험을 읽고, 부적을 챙기는 비용을 감수하며, 신당 아이템 탈취 후 종이문 봉인으로 귀신 추격을 한 번 차단한다.

## 구조

### Artifact Appraisal

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Domain/ArtifactAppraisal.cs`

- `ArtifactDefinition`을 받아 플레이어용 짧은 설명을 만든다.
- 표시 항목: 가치, 무게, 손 슬롯, 원한 상승량, 특수 태그.
- `ArtifactPickup.InteractionLabel`과 HUD 보조 텍스트가 같은 표현을 쓰게 해 중복 문구를 줄인다.

### ArtifactPickup 확장

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Interaction/ArtifactPickup.cs`

- 기존 `[E] 물건 줍기 - 이름` 형식은 유지한다.
- 이름 뒤 또는 보조 subject에 `Value`, `Weight`, `Hands`, `Risk`, `Talisman` 정보를 포함한다.
- `InvalidInteractionReason`은 손 슬롯 부족과 무게 부족을 구분한다.

### PaperDoorInteraction 피드백

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Interaction/PaperDoorInteraction.cs`

- 봉인/찢기 결과를 외부에서 읽을 수 있는 `LastDecisionText`, `SealRemainingSeconds`를 제공한다.
- 부적 없이 찢을 때는 `GameLoopController`에 위험 cue를 전달할 수 있게 optional reference를 둔다.
- 봉인 상태에서는 기존처럼 collider를 유지하고, 찢어진 상태에서는 collider를 꺼서 시야/추격이 열린다.

### GameLoopController Folklore Hooks

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/GameLoopController.cs`

- `RegisterPaperDoorTorn(PaperDoorInteraction door)`와 `RegisterPaperDoorSealed(PaperDoorInteraction door)`를 추가한다.
- 찢기: 피드백 메시지, 원한 소폭 증가 또는 위협 cue.
- 봉인: 피드백 메시지, 사운드 cue, HUD/단말기에 “sealed route” 상태 표시.

### Player-Driven Folklore Proof

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Tests/PlayMode/PlayerDrivenFolkloreDecisionTests.cs`

- 실제 씬에서 봉고 -> 고택 -> 부적 획득 -> 신당 아이템 탈취 -> 귀신 활성 -> 종이문 봉인 -> 봉고 귀환을 검증한다.
- 기존 player-driven harness를 재사용하되, 종이문/부적 checkpoint를 추가한다.

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Editor/KHorrorFolkloreDecisionProofCapture.cs`

- 실제 `KHorror_Main.unity` 기반 PNG 5장 이상과 리포트를 생성한다.
- 산출물:
  - `01-appraise-talisman.png`
  - `02-pick-risk-relic.png`
  - `03-seal-paper-door.png`
  - `04-ghost-blocked-by-seal.png`
  - `05-return-with-folklore-cargo.png`
  - `Artifacts/Reports/folklore-decision-loop-proof.md`

## 검증 전략

- Task마다 RED 테스트를 먼저 만들고 실패 이유를 확인한다.
- 도메인 문구와 상호작용 분기는 EditMode로 빠르게 검증한다.
- 실제 런 사용 여부는 PlayMode와 Editor 캡처 테스트로 증명한다.
- 전체 Spec 완료 시 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.
- 코드/문서/증빙 커밋은 나누어 `origin/unity-conversion`에 푸시한다.

## 비범위

- 새 AI pathfinding 시스템 전체 교체는 하지 않는다.
- 새 상용 에셋 다운로드는 하지 않는다.
- Godot 파일은 수정하지 않는다.
- 최종 빌드 패키징은 하지 않는다.

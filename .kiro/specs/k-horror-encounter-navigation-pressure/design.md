# Design Document

## Overview

이번 Spec은 "몬스터가 존재한다"에서 "몬스터가 동선을 바꾼다"로 체감 품질을 끌어올린다. 핵심은 세 계층이다.

1. `RouteThreatGraph`: 고택의 의미 있는 동선 지점을 명시한다.
2. `EncounterPacingDirector`: 현재 route phase, 신당 탈취 여부, 화물 보유, 위협 단계, cooldown을 보고 압박 event를 고른다.
3. `EnemyRouteIntent`: 귀신/도깨비가 어떤 노드를 막거나, 추적하거나, 유인하는지 표현한다.

초기 구현은 NavMesh 대신 현재 프로젝트의 절차적 씬 생성 방식과 테스트 하네스에 맞춘 경량 도메인 모델로 시작한다. 이후 Unity NavMeshAgent로 확장할 수 있도록 API는 순수 C# 도메인과 MonoBehaviour marker를 분리한다.

## Architecture

### Domain

- `RouteThreatNode`
  - `Id`, `DisplayName`, `Territory`, `Position`, `Tags`
  - route decision과 proof report에서 공통으로 사용하는 읽기 모델

- `RouteThreatEdge`
  - `FromId`, `ToId`, `Distance`, `Tags`, `RiskScore`
  - main/side/choke/paper-door/shrine/extraction 구분

- `RouteThreatGraph`
  - node/edge 추가, 연결성 검사, shortest-ish route 조회
  - 신당 route와 extraction route가 충분히 길고 막힌 우회가 아닌지 테스트 가능하게 한다.

- `EncounterPacingDirector`
  - 입력: `EncounterPacingContext`
  - 출력: `EncounterPressureDecision`
  - `Approach`, `ShrineGrace`, `ShrineEscape`, `ExtractionReturn`, `TimedOut` phase를 가진다.
  - segment cooldown과 active budget을 본다.

- `EnemyRouteIntent`
  - `IntentType`: `None`, `Stalk`, `Intercept`, `BlockRoute`, `Lure`, `Attack`, `BlockedBySeal`, `ReturnHome`
  - `SourceNodeId`, `TargetNodeId`, `ReadableCue`, `ViableResponses`

### Runtime

- `RouteThreatMarker`
  - Unity scene object에 route node id/tag/territory를 부여한다.
  - scene builder에서 marker를 생성한다.

- `RouteThreatGraphProvider`
  - marker를 읽어 domain graph를 만든다.
  - 테스트에서는 순수 C# builder를 직접 쓰고, PlayMode에서는 scene marker를 읽는다.

- `RuntimeThreatSpawner`
  - 기존 hard-coded territory 추정은 유지하되, route graph/territory resolver가 있으면 route-aware context를 우선 사용한다.
  - Task 2 이후 `EncounterPacingDirector` 결과를 threat cue/spawn 결정에 반영한다.

- `EnemyBrain`, `GhostEnemy`, `DokkaebiEnemy`
  - 기존 직선 추적은 fallback으로 둔다.
  - route graph가 있을 때는 intent를 산출하고, intent target node를 기준으로 움직임/상태를 결정한다.

## Testing Strategy

- EditMode RED/GREEN 우선
  - `RouteThreatGraphTests`
  - `EncounterPacingDirectorTests`
  - `EnemyRouteIntentTests`

- Scene/PlayMode 증빙
  - `RouteThreatSceneIntegrityTests`: `KHorror_Main`에 route markers가 있고 신당 route가 충분히 길다는 것을 검증한다.
  - `EncounterNavigationPressureProofTests`: 신당 탈취 후 압박 event와 플레이어 선택이 proof로 기록되는지 검증한다.

- Proof artifacts
  - `Unity_Migration/KHorrorUnity/Artifacts/Screenshots/encounter-navigation-pressure/*`
  - `Unity_Migration/KHorrorUnity/Artifacts/Reports/encounter-navigation-pressure-proof.md`

## Implementation Notes

- 기존 Godot 파일은 읽기 전용 참고로 유지한다.
- Unity 프로젝트 경로 안에서만 수정한다.
- 큰 씬 파일 직접 편집보다 `KHorrorBootstrapSceneBuilder.cs`를 수정하고 씬을 재생성하는 방식을 선호한다.
- 문서와 코드 커밋은 분리한다.
- 기존 completed Spec은 되돌리지 않는다.

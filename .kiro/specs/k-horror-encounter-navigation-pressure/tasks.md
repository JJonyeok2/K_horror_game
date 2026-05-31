# Implementation Plan

- [x] Task 1. 루트 위협 그래프 RED/GREEN
  - `RouteThreatGraphTests`를 먼저 작성해 봉고, 숲길, 대문, 마당, 본채, 종이문, 후원, 신당, 복귀 지점 node와 연결성을 요구한다.
  - `RouteThreatNode`, `RouteThreatEdge`, `RouteThreatGraph`, `RouteThreatTag`를 구현한다.
  - `RouteThreatMarker`와 `RouteThreatGraphProvider`를 추가하고 bootstrap scene builder에 marker 생성을 연결한다.
  - `RouteThreatSceneIntegrityTests`로 `KHorror_Main`에 신당까지 긴 경로와 막힌 우회 검증 marker가 있는지 확인한다.
  - 관련 EditMode 테스트, 필요한 PlayMode/scene integrity 테스트, `git diff --check`를 실행한다.
  - 코드 커밋/푸시 후 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED 컴파일 실패 `RouteThreatTag`/`RouteThreatGraph` 미구현 확인, `RouteThreatGraphTests` 3/3, `RouteThreatSceneIntegrityTests` 3/3, 전체 EditMode 205/205, `git diff --check`, 코드 커밋 `63fb482`, push `origin/unity-conversion`.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 5.1, 5.2_

- [x] Task 2. 위협 페이싱 디렉터 RED/GREEN
  - `EncounterPacingDirectorTests`를 먼저 작성해 grace window, segment cooldown, cargo return pressure, active budget, territory restriction을 요구한다.
  - `EncounterRunPhase`, `EncounterPacingContext`, `EncounterPressureDecision`, `EncounterPacingDirector`를 구현한다.
  - `ThreatDirector` 또는 `RuntimeThreatSpawner`가 route phase context를 받을 수 있도록 최소 연결 지점을 만든다.
  - 신당 탈취 직후 즉시 공격형 스폰이 나오지 않고, 복귀 segment별 압박 event가 기록되는지 테스트한다.
  - 관련 EditMode 테스트와 `git diff --check`를 실행한다.
  - 코드 커밋/푸시 후 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED 컴파일 실패 `EncounterPacingContext` 미구현 확인, `EncounterPacingDirectorTests` 5/5, `RuntimeThreatSpawnerPacingTests` 2/2, 전체 EditMode 212/212, 전체 PlayMode 8/8, `git diff --check`, 코드 커밋 `d35f22d`, push `origin/unity-conversion`.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 5.1, 5.2_

- [x] Task 3. 몬스터 route behavior RED/GREEN
  - `EnemyRouteIntentTests`, `GhostRouteIntentTests`, `DokkaebiRouteIntentTests`를 먼저 작성한다.
  - `EnemyRouteIntent`, `EnemyRouteIntentType`, `EnemyRoutePlanner`를 구현한다.
  - 귀신은 고택 내부 node 기준 stalk/intercept/blocked-by-seal intent를 산출하고, 도깨비는 숲 node 기준 lure/block intent를 산출한다.
  - `EnemyBrain`, `GhostEnemy`, `DokkaebiEnemy`에 route intent를 읽는 최소 integration을 추가하되 기존 direct chase는 fallback으로 유지한다.
  - 종이문 봉인/찢김 상태에 따른 intent 변화를 테스트한다.
  - 관련 EditMode 테스트와 `git diff --check`를 실행한다.
  - 코드 커밋/푸시 후 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED 컴파일 실패 `EnemyRouteIntent` 미구현 확인, `EnemyRouteIntentTests` 4/4, `EnemyRouteIntentIntegrationTests` 2/2, 전체 EditMode 218/218, 전체 PlayMode 8/8, `git diff --check`, 코드 커밋 `972c2be`, push `origin/unity-conversion`.
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 5.1, 5.2_

- [x] Task 4. 내비게이션 위험 피드백과 증빙 생성
  - `EncounterNavigationPressureProofTests`와 proof capture RED 테스트를 먼저 작성한다.
  - route pressure event를 HUD/terminal/debug report가 읽을 수 있는 cue log로 남긴다.
  - audio occlusion/behind-door cue와 도깨비 lure cue를 route node 기준으로 기록한다.
  - `KHorrorEncounterNavigationPressureProofCapture`를 추가해 PNG와 markdown report를 생성한다.
  - 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.
  - 코드/증빙/문서 커밋을 논리 단위별로 나눠 push한다.
  - Unity Editor를 열어 사용자 테스트 가능 상태로 둔 뒤 이번 Spec 작업을 중단한다.
  - 완료 증빙: RED `forest_dokkaebi_lure` proof-report assertion 실패 확인 후 lure cue coverage 추가, targeted proof capture 1/1 GREEN.
  - 완료 증빙: 최종 전체 EditMode 223/223, 전체 PlayMode 8/8, `git diff --check` exit 0.
  - 완료 증빙: 코드 커밋 `0066f63`, proof capture 커밋 `f66768f`, 증빙 커밋 `93d5019`, 모두 `origin/unity-conversion` push.
  - 완료 증빙: `Unity_Migration/KHorrorUnity/Artifacts/Reports/encounter-navigation-pressure-proof.md` 및 `Unity_Migration/KHorrorUnity/Artifacts/Screenshots/encounter-navigation-pressure/` 생성.
  - _Requirements: 4.1, 4.2, 4.3, 4.4, 4.5, 5.1, 5.2, 5.3, 5.4_

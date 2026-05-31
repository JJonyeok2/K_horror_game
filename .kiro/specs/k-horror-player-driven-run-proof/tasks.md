# Implementation Plan

- [x] Task 1. 플레이어 입력/이동 하네스 RED/GREEN
  - `PlayerDrivenRunProofTests`를 추가해 `PlayerDrivenRunHarness` 또는 동등한 테스트 helper가 없으면 실패하는 RED 테스트를 작성한다.
  - `UnityPlayerController`에 deterministic manual input 진입점을 추가하되 기존 movement/stamina/jump/drop 로직을 공유한다.
  - 이동, sprint 15초 스태미너 감소, jump 후 착지, HUD 스태미너 갱신을 검증한다.
  - 대상 PlayMode 테스트와 전체 PlayMode 테스트를 실행한다.
  - `git diff --check`를 실행하고 기능/테스트 단위로 커밋/푸시한다.
  - 검증: RED `ManualMoveForTest` 누락 실패 확인, 대상 PlayMode 1/1 pass, 전체 PlayMode 5/5 pass, 전체 EditMode 160/160 pass, `git diff --check` pass.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 5.1, 5.2, 5.4, 5.5_

- [x] Task 2. 봉고차에서 신당까지 player-driven route 증명
  - 하네스가 실제 `KHorror_Main`에서 봉고 내부 단말기 프롬프트를 바라보고 조작하는 흐름을 검증한다.
  - 봉고 하차 후 숲길, 대문, 마당, 본채/사랑채 주변, 후방 신당까지 최소 5개 checkpoint를 `CharacterController` 이동 경로로 통과하게 한다.
  - 각 checkpoint에서 ground raycast, 플레이어 높이, route escape blocker, 중앙 프롬프트/HUD 상태를 검증한다.
  - 대문은 옆 틈 우회가 아니라 정문 interaction 경로로만 내부 진입이 증명되게 한다.
  - 대상 PlayMode 테스트와 전체 PlayMode 테스트를 실행하고 커밋/푸시한다.
  - 검증: 타깃 PlayMode `PlayerDrivenRouteReachesGateAndShrineCheckpoints` 1/1 pass, 전체 PlayMode 6/6 pass, 전체 EditMode 160/160 pass, `git diff --check` pass.
  - _Requirements: 1.2, 2.3, 3.1, 3.2, 3.3, 3.4, 3.5, 5.1, 5.2, 5.4, 5.5_

- [x] Task 3. player-driven 위협/피격/화물/정산 루프 증명
  - 신당 최고 가치 아이템 획득 후 HUD 원한 단계가 최고 단계로 갱신되는지 검증한다.
  - grace 종료 후 복수 귀신이 실제 씬에서 활성화되고 renderer/collider/audio occlusion이 연결되는지 검증한다.
  - 플레이어가 귀신 공격 범위에 들어갔을 때 체력 감소 또는 피격 피드백이 발생하는지 검증한다.
  - 화물을 든 상태에서 귀환 봉고 적재 구역으로 이동해 `G` 입력 경로로 적재하고 손 오브젝트가 사라지는지 검증한다.
  - 허브 복귀 후 단말기 정산으로 쿼터/획득액/HUD 피드백이 갱신되는지 검증한다.
  - 대상 PlayMode 테스트, 전체 PlayMode, 전체 EditMode를 실행하고 커밋/푸시한다.
  - 검증: 대상 PlayMode `PlayerDrivenThreatCargoAndSettlementLoop` pass, 전체 PlayMode 7/7 pass, 30초 제한 대응 분할 EditMode 16개 클래스 pass, `git diff --check` pass.
  - _Requirements: 2.4, 4.1, 4.2, 4.3, 4.4, 4.5, 5.1, 5.2, 5.4, 5.5_

- [x] Task 4. 1인칭 HUD 스크린샷과 player-driven run 리포트 생성
  - `PlayerDrivenRunProofCapture` 또는 PlayMode 하네스 기반 캡처 유틸리티를 추가해 `Artifacts/Screenshots/player-driven-run` 아래 6개 PNG를 생성한다.
  - 각 스크린샷에 HUD, 중앙 프롬프트, 손에 든 화물, 위협 단계, 적재/정산 상태 중 해당 장면의 핵심 UI가 보이게 한다.
  - `Artifacts/Reports/player-driven-run-proof.md`에 커밋 SHA, 장면별 플레이어 위치, 맵, 원한 단계, 적재 가치, 활성 위협 actor 수, PNG 크기를 기록한다.
  - 리포트와 PNG 파일 크기/비어있지 않음 검사를 자동 테스트로 추가한다.
  - 캡처를 최신 커밋 기준으로 재실행하고 artifacts만 별도 커밋/푸시한다.
  - 검증: RED `KHorrorPlayerDrivenRunProofCapture` 누락 실패 확인, GREEN `PlayerDrivenRunProofCaptureTests` pass, 전체 PlayMode 7/7 pass, 관련 EditMode 3개 클래스 pass, 실제 산출물 6 PNG 및 리포트 파일 크기/내용 검사 pass, `git diff --check` pass.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 5.1, 5.2, 5.3, 5.4, 5.5, 5.6_

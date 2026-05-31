# Implementation Plan

- [x] Task 1. 계약/하루/런 타이머 도메인 RED/GREEN
  - `ContractRunStateTests`를 먼저 추가해 새 도메인 타입이 없으면 실패하는 RED 테스트를 작성한다.
  - 초기 상태가 `Day 1`, 남은 일수, 목표 쿼터, 회수 금액, 비활성 런 타이머를 갖는지 검증한다.
  - 고택 런 시작, 시간 감소, 경고 임계값, timeout 결과를 검증한다.
  - 하루 종료 시 쿼터 성공/실패, 실패 카운트, 다음 계약 목표 증가를 검증한다.
  - `ContractRunState`와 필요한 작은 `QuotaTracker` helper를 구현한다.
  - 대상 EditMode 테스트, 관련 도메인 테스트, `git diff --check`를 실행하고 커밋/푸시한다.
  - 검증: RED `ContractRunState`/결과 enum 누락 컴파일 실패 확인, GREEN `ContractRunStateTests` 5/5 pass, `BongoRunStateMachineTests` 8/8 pass, `GameLoopControllerTests` 6/6 pass, 전체 EditMode 166/166 pass, `git diff --check` pass.
  - _Requirements: 1.1, 1.4, 1.5, 1.6, 2.1, 2.3, 2.4, 5.1, 5.2, 5.4, 5.5_

- [x] Task 2. GameLoopController, HUD, 봉고 단말기 통합
  - `GameLoopControllerTests`, `HudPresenterTests`, `VanTerminalControllerTests`에 RED 테스트를 추가한다.
  - 봉고에서 고택으로 이동 완료 시 런 타이머가 시작되고, 귀환 시 정지되는지 검증한다.
  - HUD에 남은 시간과 경고 상태가 표시되는지 검증한다.
  - 봉고 단말기에 일차, 남은 일수, 쿼터, 회수액, 적재 화물 가치, 마지막 런 결과가 표시되는지 검증한다.
  - 허브 정산이 `QuotaTracker`와 `ContractRunState`를 동시에 갱신하게 연결한다.
  - 대상 EditMode/PlayMode 테스트, `git diff --check`를 실행하고 기능 단위로 커밋/푸시한다.
  - 검증: RED `GameLoopController.Contract`/`TickContractRunForTest` 누락 컴파일 실패 확인, GREEN `GameLoopControllerTests` 9/9 pass, `HudPresenterTests` 4/4 pass, `VanTerminalControllerTests` 9/9 pass, 전체 EditMode 171/171 pass, 전체 PlayMode 7/7 pass, `git diff --check` pass.
  - _Requirements: 1.2, 1.3, 2.1, 2.2, 2.3, 2.5, 5.1, 5.2, 5.4, 5.5_

- [x] Task 3. 사망/실패/화물 보존 루프 구현
  - `PlayerDamageReceiverTests`, `UnityPlayerController` 관련 테스트, `VanCargoHold` 관련 테스트에 RED 케이스를 추가한다.
  - 체력 0에서 `Downed` 이벤트가 한 번만 발생하고 이동/상호작용/드롭 입력이 제한되는지 검증한다.
  - 손에 든 아이템은 사망 시 고택에 드롭되거나 손실 처리되고, 봉고에 이미 적재된 화물은 유지되는지 검증한다.
  - 사망 후 런 실패가 기록되고 봉고 허브로 복귀하며 체력/이동 가능 상태가 리셋되는지 검증한다.
  - 허브 안전 상태에서는 몬스터 피해와 런 타이머 실패가 발생하지 않는지 검증한다.
  - 대상 EditMode/PlayMode 테스트, `git diff --check`를 실행하고 기능 단위로 커밋/푸시한다.
  - 검증: RED `PlayerDamageReceiver.Downed`, `UnityPlayerController.SetRunInputLocked`, `GameLoopController.TickRunFailureRecoveryForTest` 누락 컴파일 실패 확인, `PlayerDamageReceiverTests` 1/1 pass, `PlayerInteractorPromptTests` 2/2 pass, `GameLoopControllerTests` 11/11 pass, 전체 EditMode 175/175 pass, 전체 PlayMode 7/7 pass, `git diff --check` pass.
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 5.1, 5.2, 5.4, 5.5_

- [x] Task 4. Timeout 위협 강화와 실제 씬 증빙 캡처
  - `ThreatDirectorTests`, `RuntimeThreatSpawner` 관련 테스트, 새 `ContractRunProofCaptureTests`에 RED 케이스를 추가한다.
  - 런 timeout이 원한/위협 평가를 강화하고 실제 귀신 actor 활성화로 이어지는지 검증한다.
  - 신당 최고 가치 아이템 탈취 후 timeout 상태에서 최고 위협 단계가 유지되고 스폰 압박이 보이는지 검증한다.
  - `KHorrorContractRunProofCapture`를 구현해 실제 `KHorror_Main` 기반 PNG 5장 이상과 리포트를 생성한다.
  - 리포트에 커밋 SHA, 시간, 체력, 쿼터, 적재 가치, active threat 수, PNG 크기를 기록한다.
  - 대상 테스트, 전체 PlayMode, 관련 EditMode, `git diff --check`를 실행하고 코드/증빙/문서 커밋을 나눠 푸시한다.
  - 최종적으로 사용자 테스트를 위해 Unity Editor를 연 뒤 이번 Spec 작업을 중단한다.
  - 검증: RED `ThreatDirectorContext.isRunTimedOut` 누락 컴파일 실패 확인, `ThreatDirectorTests` 9/9 pass, `ContractRunProofCaptureTests` 1/1 pass, 전체 EditMode 177/177 pass, 전체 PlayMode 7/7 pass, 실제 `Artifacts/Screenshots/contract-run-loop` PNG 5장 및 `Artifacts/Reports/contract-run-loop-proof.md` 생성, `git diff --check` pass.
  - _Requirements: 2.4, 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 5.1, 5.2, 5.3, 5.4, 5.5, 5.6_

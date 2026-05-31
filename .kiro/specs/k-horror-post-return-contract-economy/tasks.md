# Implementation Plan

- [x] Task 1. 귀환 후 단말기 선택 메뉴 RED/GREEN
  - `VanTerminalCommand` 값 객체와 선택지 목록 테스트를 먼저 작성한다.
  - 봉고 허브에서 적재 화물이 있을 때 `OperateBongoTerminal()`이 자동 정산하지 않고 화물 검토 피드백을 띄우는 RED 테스트를 작성한다.
  - `GameLoopController.AvailableTerminalCommands()`와 `ExecuteTerminalCommand()`를 구현한다.
  - `VanTerminalController` 본문에 선택지와 비활성 사유가 표시되는지 검증한다.
  - 관련 EditMode 테스트, `git diff --check` 실행 후 코드 커밋/푸시와 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED 컴파일 실패 `VanTerminalCommand`/`VanTerminalCommandType` 누락 확인, `GameLoopControllerTests` 13/13, `VanTerminalControllerTests` 10/10, `MainSceneCompletesPhysicalCargoReturnAndSettlementLoop` 1/1, `git diff --check`, 코드 commit `166aac7`, push `origin/unity-conversion`.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 5.1, 5.2, 5.3, 5.4_

- [x] Task 2. 쿼터 부족 하루 마감과 부채 압박 RED/GREEN
  - 쿼터 부족 상태에서 `EndDay` 명령이 남은 일수를 줄이는 RED 테스트를 작성한다.
  - 마지막 날 쿼터 부족 마감이 부채와 실패 카운트를 증가시키는 RED 테스트를 작성한다.
  - 쿼터 달성 마감이 다음 계약으로 넘어가고 단말기에 다음 쿼터를 표시하는 테스트를 작성한다.
  - `GameLoopController.EndContractDay()`와 단말기 피드백/본문 표시를 구현한다.
  - 관련 EditMode 테스트, `git diff --check` 실행 후 코드 커밋/푸시와 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED에서 `EndDay` 비활성/실패 명령 확인, `GameLoopControllerTests` 15/15, `VanTerminalControllerTests` 11/11, `ContractRunStateTests` 5/5, `git diff --check`, 코드 commit `6e26f62`, push `origin/unity-conversion`.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 5.1, 5.2, 5.3, 5.4_

- [x] Task 3. 화물 목록과 선택 정산/보관 RED/GREEN
  - 여러 화물의 manifest가 이름, 가치, 무게, 손 슬롯을 표시하는 RED 테스트를 작성한다.
  - 특정 화물만 정산하면 나머지 화물이 물리 화물칸에 남는 RED 테스트를 작성한다.
  - 사라진 화물 또는 잘못된 인덱스 정산 실패 테스트를 작성한다.
  - `VanCargoHold` 선택 소비 API와 `GameLoopController.SellCargoAt()`를 구현한다.
  - 관련 EditMode 테스트, 전체 PlayMode 스모크, `git diff --check` 실행 후 코드 커밋/푸시와 문서 체크 커밋/푸시를 분리한다.
  - 완료 증빙: RED에서 `CargoManifestText`/`TryConsumeCargoAt`/`SellCargoAt` 누락 확인, `VanCargoHoldTests` 12/12, `GameLoopControllerTests` 17/17, `VanTerminalControllerTests` 12/12, 전체 PlayMode 8/8, `git diff --check`, 코드 commit `161b479`, push `origin/unity-conversion`.
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 5.1, 5.2, 5.3, 5.4_

- [x] Task 4. 귀환 후 계약 경제 증빙 생성과 전체 검증
  - 증빙 생성 테스트가 PNG 4개와 리포트를 요구하도록 RED 테스트를 작성한다.
  - `KHorrorPostReturnContractEconomyProofCapture`를 구현해 단말기 검토, 일부 정산/보관, 쿼터 부족 하루 마감, 쿼터 달성 마감을 캡처한다.
  - 리포트에 커밋 SHA, 화물 목록, 판매/보관 가치, 쿼터, 남은 일수, 부채, 실패 횟수, PNG 크기를 기록한다.
  - 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.
  - 코드/산출물/문서 커밋을 나누어 `origin/unity-conversion`에 푸시한다.
  - Unity Editor를 열어 사용자 테스트가 가능하게 한 뒤 이 Spec 이후 새 작업을 시작하지 않고 중단한다.
  - 완료 증빙: RED에서 `KHorrorPostReturnContractEconomyProofCapture` 누락 확인, `PostReturnContractEconomyProofCaptureTests` 1/1, 전체 EditMode 199/199, 전체 PlayMode 8/8, `git diff --check`, 코드 commit `60a33ec`, 산출물 commits `15df1f2`, `c791c1a`, push `origin/unity-conversion`.
  - _Requirements: 4.1, 4.2, 4.3, 4.4, 4.5, 5.1, 5.2, 5.3, 5.4, 5.5_

# Implementation Plan

- [x] Task 1. 아이템 감정 문구와 프롬프트 RED/GREEN
  - `ArtifactAppraisalTests`를 추가해 가치, 무게, 손 슬롯, 원한, 부적/신당 태그 문구를 검증한다.
  - `ArtifactPickup` 프롬프트가 이름뿐 아니라 감정 정보를 포함하는지 검증한다.
  - 손 슬롯 부족과 무게 부족의 거절 사유가 구분되는지 검증한다.
  - `ArtifactAppraisal` 도메인 helper와 `ArtifactPickup` UI 문구를 구현한다.
  - 대상 EditMode 테스트, 관련 HUD/Interactor 테스트, `git diff --check`를 실행하고 커밋/푸시한다.
  - 완료 증빙: `ArtifactAppraisalTests` 5/5, 전체 EditMode 182/182, 전체 PlayMode 7/7, `git diff --check`, commit `9d59bec`, push `origin/unity-conversion`.
  - _Requirements: 1.1, 1.2, 1.3, 1.5, 5.1, 5.2, 5.4, 5.5_

- [x] Task 2. 부적/종이문 선택 피드백과 위험 cue 구현
  - `PaperDoorInteractionTests`에 봉인/찢기 결정 텍스트, seal timer, GameLoop 피드백 RED 테스트를 추가한다.
  - 부적 사용 시 `Sealed`, 부적 소모, seal 남은 시간, 귀신 차단 상태가 UI로 읽히는지 검증한다.
  - 부적 없이 찢을 때 피드백과 원한/위협 cue가 발생하는지 검증한다.
  - `PaperDoorInteraction`과 `GameLoopController` folklore hook을 구현한다.
  - 대상 EditMode 테스트, 전체 관련 PaperDoor/EnemyBrain 테스트, `git diff --check`를 실행하고 커밋/푸시한다.
  - 완료 증빙: `PaperDoorInteractionTests` 8/8, 전체 EditMode 185/185, 전체 PlayMode 7/7, `git diff --check`, commit `0cca453`, push `origin/unity-conversion`.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 3.1, 3.2, 3.3, 3.4, 5.1, 5.2, 5.4, 5.5_

- [x] Task 3. Player-driven 부적-봉인-신당 회수 루프 증명
  - `PlayerDrivenFolkloreDecisionTests`를 추가해 실제 `KHorror_Main`에서 부적 획득 후 신당 탈취와 종이문 봉인을 요구하는 RED 테스트를 작성한다.
  - 기존 `PlayerDrivenRunHarness`에 부적/종이문 checkpoint driving helper를 추가한다.
  - 귀신이 봉인된 종이문을 통과하지 못하고 플레이어가 귀환 루프를 계속할 수 있음을 검증한다.
  - 대상 PlayMode 테스트와 전체 PlayMode, 관련 EditMode를 실행하고 커밋/푸시한다.
  - 완료 증빙: `PlayerDrivenTalismanSealBlocksGhostAfterShrineTheft` 1/1, 전체 PlayMode 8/8, `PaperDoorInteractionTests` 8/8, 전체 EditMode 185/185, `git diff --check`, commit `7961b0f`, push `origin/unity-conversion`.
  - _Requirements: 3.5, 4.1, 4.2, 4.3, 5.1, 5.2, 5.4, 5.5_

- [x] Task 4. Folklore decision proof 스크린샷/리포트 생성
  - `FolkloreDecisionProofCaptureTests`를 추가해 PNG 5장과 리포트 생성을 RED로 요구한다.
  - `KHorrorFolkloreDecisionProofCapture`를 구현해 실제 씬에서 부적 감정, 신당 위험 물건, 종이문 봉인, 귀신 차단, 귀환 장면을 캡처한다.
  - 리포트에 커밋 SHA, 부적 획득 여부, 봉인 문 상태, 귀신 차단 여부, 화물 가치, 쿼터 상태, PNG 크기를 기록한다.
  - 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.
  - 코드/증빙/문서 커밋을 나누어 푸시한다.
  - 완료 증빙: `FolkloreDecisionProofCaptureTests` 1/1, 전체 EditMode 186/186, 전체 PlayMode 8/8, `git diff --check`, code commit `04d9bc1`, artifacts commit `36ed7e6`, push `origin/unity-conversion`.
  - _Requirements: 4.1, 4.2, 4.3, 4.4, 4.5, 5.1, 5.2, 5.3, 5.4, 5.5_

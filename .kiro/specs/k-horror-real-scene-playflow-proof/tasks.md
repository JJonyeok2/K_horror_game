# Implementation Plan

- [x] Task 1. 실제 씬 기반 플레이 흐름 스크린샷 증빙
  - `RealScenePlayflowProofTests`를 추가해 실제 씬 캡처 유틸리티와 리포트 생성을 요구하는 RED 테스트를 작성한다.
  - `KHorrorRealSceneProofCapture`를 추가해 `KHorror_Main.unity` 실제 씬에서 6개 플레이 흐름 컷을 캡처한다.
  - `Artifacts/Reports/real-scene-playflow-proof.md`에 커밋 SHA, 촬영 기준 오브젝트, PNG 크기를 기록한다.
  - 생성 PNG가 빈 파일이 아닌지 테스트로 검증한다.
  - 관련 EditMode 테스트, 전체 EditMode 테스트, `git diff --check`를 실행하고 커밋/푸시한다.
  - 검증: `RealScenePlayflowProofTests` 1/1 pass, `TestResults-RealSceneTask1-FullEditMode.xml` 159/159 pass, `git diff --check` pass. 증빙: `Artifacts/Screenshots/real-scene-playflow/*.png`, `Artifacts/Reports/real-scene-playflow-proof.md`.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 4.1, 4.3, 4.4, 4.5_

- [x] Task 2. 실제 씬 PlayMode 루프 증거 강화
  - `PlayModeFlowSmokeTests`에 실제 프롬프트/손 오브젝트/화물 재픽업/허브 정산 UI 검증 테스트를 추가한다.
  - 봉고차 단말기, 대문, 아이템, 귀환 봉고, 허브 cargo hold를 실제 씬 오브젝트로 찾아 상호작용한다.
  - 아이템 획득 후 `Held_*` 오브젝트가 카메라 하위에 생기는지 검증한다.
  - 귀환 봉고에서 `G` 적재 후 `E` 재픽업, 재적재, 허브 복귀, 즉시 정산까지 확인한다.
  - 전체 PlayMode 테스트와 `git diff --check`를 실행하고 커밋/푸시한다.
  - 검증: `MainScenePromptsHeldViewsCargoRepickupAndSettlementTerminalStayConnected` 1/1 pass, 전체 PlayMode 3/3 pass, 전체 EditMode 159/159 pass, `git diff --check` pass.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 4.1, 4.2, 4.3, 4.4_

- [x] Task 3. 최고 위협 단계 복수 몬스터 체감 강화
  - 최고 원한 단계에서 귀신/도깨비가 단계 예산에 맞춰 복수 활성화되는 RED 테스트를 추가한다.
  - `RuntimeThreatSpawner`가 최고 단계 평가 시 남은 actor pool을 territory 규칙에 맞게 보강 활성화하도록 구현한다.
  - 활성화된 위협 actor의 렌더러, 콜라이더, 오디오 오클루전 연결을 테스트한다.
  - 실제 씬 신당 탈취 흐름에서 grace 이후 복수 귀신이 활성화되는지 검증한다.
  - 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행하고 커밋/푸시한다.
  - 검증: Task 3 RED 27개 중 2개 실패 확인, 위협 EditMode 묶음 27/27 pass, 신당 최고 위협 PlayMode 대상 1/1 pass, 전체 PlayMode 4/4 pass, 전체 EditMode 160/160 pass, `git diff --check` pass.
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 4.1, 4.2, 4.3, 4.4_

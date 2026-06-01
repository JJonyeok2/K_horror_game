# Implementation Plan

- [ ] Task 1. 1인칭 held artifact 표현 RED/GREEN
  - `UnityPlayerController` held-view 테스트를 먼저 작성해 대형 신당 아이템이 흰 전체 박스로 보이지 않고, 소형 아이템이 좌/우 손 anchor에 들어가는지 검증한다.
  - prompt overlap guard 테스트를 추가해 중앙 하단 상호작용 문구가 held prop에 완전히 가려지지 않게 한다.
  - held prop 생성 helper를 정리하고 artifact size/value에 맞는 mesh scale, material color, alpha를 적용한다.
  - 재픽업 후 같은 held prop 규칙이 복구되는지 `VanCargoHoldTests` 또는 controller 테스트로 확인한다.
  - 관련 EditMode 테스트, 전체 EditMode/PlayMode 영향 검증, `git diff --check`를 실행한다.
  - 코드 커밋과 문서 체크 커밋을 분리해 `origin/unity-conversion`에 push한다.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 4.4, 4.5_

- [ ] Task 2. 봉고 내부 단말기와 열린 적재 공간 고도화
  - 씬 integrity RED 테스트를 추가해 허브/귀환 봉고에 terminal screen, open cargo bay mesh, visible cargo slots가 존재해야 함을 검증한다.
  - `KHorrorBootstrapSceneBuilder`의 봉고 생성 코드를 수정해 문이 열린 적재 공간과 cargo slot 프롭을 명확히 배치한다.
  - `VanTerminalController`/`BongoMonitorDisplay`가 적재 가치, 화물 수, 쿼터, 정산 결과를 패널 안에 표시하는지 테스트한다.
  - `G` 적재 후 cargo item이 열린 cargo bay 안에 보이는 위치로 스폰되는지 검증한다.
  - 관련 EditMode 테스트, 전체 PlayMode smoke, `git diff --check`를 실행한다.
  - 코드 커밋과 문서 체크 커밋을 분리해 `origin/unity-conversion`에 push한다.
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 4.4, 4.5_

- [ ] Task 3. 귀신/도깨비 threat silhouette 고도화
  - RED 테스트를 작성해 활성화된 ghost/dokkaebi actor가 단순 capsule renderer만 가진 경우 실패하게 한다.
  - `RuntimeThreatSpawner` 또는 enemy visual helper에 ghost/dokkaebi visual child 생성을 추가한다.
  - ghost는 한옥 내부용 반투명 실루엣, dokkaebi는 숲 route용 장승/가면형 실루엣을 생성한다.
  - stage 5 신당 절도 후 복수 ghost, 숲 dokkaebi, territory restriction이 동시에 유지되는지 검증한다.
  - 관련 EditMode 테스트, PlayMode threat 루프, `git diff --check`를 실행한다.
  - 코드 커밋과 문서 체크 커밋을 분리해 `origin/unity-conversion`에 push한다.
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 4.4, 4.5_

- [ ] Task 4. embodied playable slice 증빙 캡처
  - proof capture RED 테스트를 작성해 `KHorrorEmbodiedPlayableSliceProofCapture`가 없으면 실패하게 한다.
  - 6개 이상 PNG와 markdown report를 생성하는 editor capture를 추가한다.
  - report에 branch, commit SHA, scene, player position, cargo state, resentment stage, active threat count, screenshot bytes를 기록한다.
  - 최신 코드 커밋 기준으로 캡처를 실행하고 PNG/리포트 내용을 자동 테스트와 직접 이미지 확인으로 검증한다.
  - 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.
  - 코드/증빙/문서 커밋을 나누어 `origin/unity-conversion`에 push한다.
  - Unity Editor를 열어 사용자 테스트 가능 상태로 둔 뒤 이 Spec 작업을 중단한다.
  - _Requirements: 4.1, 4.2, 4.3, 4.4, 4.5_

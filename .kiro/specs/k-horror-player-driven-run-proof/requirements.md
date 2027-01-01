# Requirements Document

## 개요

이 스펙은 Unity 이관판의 실제 게임 흐름을 "테스트가 오브젝트를 직접 호출해서 성공시키는 수준"에서 "플레이어가 1인칭으로 움직이고, 화면 HUD와 상호작용 프롬프트를 보며, 위험을 감수하고 화물을 회수하는 수준"으로 끌어올리는 내부 증빙 작업이다.

이미 `k-horror-real-scene-playflow-proof`는 실제 `KHorror_Main.unity` 씬의 고정 카메라 스크린샷과 PlayMode 스모크 테스트를 만들었다. 하지만 현재 PlayMode 증명은 `Interact`, `Teleport`, `CompleteBongoTravel`, `ManualTick` 같은 테스트용 직접 호출에 많이 의존한다. 이 스펙은 사용자 테스트 없이도 "내가 직접 플레이하면 어떤 흐름으로 보이는가"를 더 강하게 검증하기 위해 입력 기반 플레이 harness, HUD 포함 스크린샷, 이동 거리/바닥/위협 피드백을 추가한다.

## Requirement 1: 입력 기반 플레이 런 하네스

**User Story:** 개발자로서, 실제 플레이어 컨트롤러 입력을 통해 이동/달리기/점프/상호작용/적재가 가능한지 자동으로 검증하고 싶다.

### Acceptance Criteria

1. WHEN PlayMode 하네스가 실행되면 THEN `KHorror_Main` 실제 씬을 로드하고 `UnityPlayerController`, `PlayerInteractor`, `HudPresenter`, `GameLoopController`를 실제 씬 오브젝트에서 찾아야 한다.
2. WHEN 이동 입력이 주입되면 THEN 플레이어 위치는 `UnityPlayerController`의 이동 로직으로 변해야 하며 테스트가 `Teleport`로 주요 구간을 건너뛰지 않아야 한다.
3. WHEN sprint 입력이 15초 이상 유지되면 THEN 스태미너가 감소하고 HUD 스태미너 표시/게이지가 갱신되어야 한다.
4. WHEN jump 입력이 주입되면 THEN 플레이어는 바닥에서 이탈한 뒤 다시 walkable ground로 착지해야 한다.
5. IF 하네스가 direct `Interact` 호출을 써야 하는 구간이 있다면 THEN 테스트 이름과 리포트에 그 구간을 명시하고, 해당 직접 호출은 travel completion처럼 시간 단축용으로만 제한해야 한다.

## Requirement 2: 1인칭 HUD 스크린샷 증빙

**User Story:** 개발자로서, 내부 테스트 산출물만 봐도 HUD, 중앙 프롬프트, 손에 든 화물, 위협 단계가 실제 플레이 화면에서 확인되기를 원한다.

### Acceptance Criteria

1. WHEN 입력 기반 증빙 캡처가 실행되면 THEN `Artifacts/Screenshots/player-driven-run` 아래에 최소 6개의 PNG가 생성되어야 한다.
2. WHEN 각 PNG가 생성되면 THEN 파일 크기와 평균 밝기/비어있지 않음 검사를 통과해야 한다.
3. WHEN 봉고 단말기, 대문, 신당 아이템, 귀환 봉고 화물, 정산 시점 화면을 캡처하면 THEN 중앙 하단 프롬프트 또는 HUD 상태가 함께 보여야 한다.
4. WHEN 신당 최고 가치 아이템을 든 화면을 캡처하면 THEN `Held_*` 1인칭 화물 오브젝트가 화면 하단/중앙 시야를 가리는 것이 확인되어야 한다.
5. WHEN 리포트가 생성되면 THEN 각 스크린샷의 파일명, 현재 커밋 SHA, 플레이어 위치, 현재 맵, 원한 단계, 적재 화물 가치, 활성 위협 actor 수를 기록해야 한다.

## Requirement 3: 실제 route traversal 검증

**User Story:** 플레이어로서, 봉고차에서 대문까지, 대문에서 본채/후방 신당까지의 동선이 실제로 걸어서 이어지는지 확인하고 싶다.

### Acceptance Criteria

1. WHEN 하네스가 봉고차에서 숲길을 따라 대문까지 이동하면 THEN 플레이어는 연속된 바닥 충돌 위에 있어야 하며 추락하지 않아야 한다.
2. WHEN 하네스가 대문 정면에 도착하면 THEN 대문 옆 틈이나 담장 끊김을 이용하지 않고 정문 상호작용 프롬프트가 잡혀야 한다.
3. WHEN 대문 진입 후 본채/사랑채/후방 신당 루트로 이동하면 THEN 테스트는 최소 5개의 route checkpoint를 통과해야 한다.
4. WHEN 각 checkpoint를 통과할 때 THEN ground raycast, 플레이어 높이, wall escape overlap 검사를 함께 수행해야 한다.
5. IF route가 너무 느려 전체 테스트 안정성을 해치면 THEN deterministic waypoint driving을 사용하되 `CharacterController.Move` 경로를 통해 이동해야 한다.

## Requirement 4: 위협/피격/복귀 루프 검증

**User Story:** 플레이어로서, 신당 물건을 훔친 뒤 귀신이 실제로 압박하고, 화물을 들고 봉고차로 돌아가 적재/정산하는 흐름이 이어지기를 원한다.

### Acceptance Criteria

1. WHEN 신당 최고 가치 아이템을 획득하면 THEN 원한 단계는 최고 단계가 되고 HUD에 반영되어야 한다.
2. WHEN grace window가 끝나면 THEN 실제 씬에서 복수 귀신이 활성화되어야 하며 actor renderer/collider/audio occlusion이 켜져 있어야 한다.
3. WHEN 플레이어가 귀신 공격 범위에 들어가면 THEN `PlayerDamageReceiver`의 체력이 감소하거나 피격 피드백이 발생해야 한다.
4. WHEN 플레이어가 화물을 들고 귀환 봉고 적재 구역에 들어가 `G`를 누르면 THEN 손 오브젝트가 사라지고 `VanCargoHold` 가치/수량이 증가해야 한다.
5. WHEN 플레이어가 허브로 복귀해 단말기 정산을 실행하면 THEN 쿼터/획득액/피드백 HUD가 갱신되어야 한다.

## Requirement 5: 작업 단위 검증과 원격 푸시

**User Story:** 개발자로서, 자는 동안 진행된 작업이 Mac에서도 바로 이어지도록 작게 커밋되고 원격에 올라가기를 원한다.

### Acceptance Criteria

1. WHEN 각 Task가 끝나면 THEN 관련 RED/GREEN 테스트를 실행해야 한다.
2. WHEN 구현이 끝나면 THEN 전체 EditMode와 전체 PlayMode 테스트를 실행해야 한다.
3. WHEN 증빙 캡처가 갱신되면 THEN PNG/리포트가 현재 커밋 기준인지 확인해야 한다.
4. WHEN 검증이 끝나면 THEN `git diff --check`를 실행해야 한다.
5. WHEN 검증이 통과하면 THEN 논리적 단위별로 커밋하고 `origin/unity-conversion`으로 푸시해야 한다.
6. WHEN 테스트 XML이나 임시 로그가 생기면 THEN 필요한 리포트/스크린샷 외에는 커밋하지 않아야 한다.

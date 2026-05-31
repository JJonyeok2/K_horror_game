# Requirements Document

## 개요

이 스펙은 Unity 이관판의 핵심 루프를 "설명용 소품 씬"이 아니라 실제 `KHorror_Main.unity` 씬에서 내부 검증하고, 사용자 테스트 없이도 화면 증빙과 자동 테스트로 게임 흐름을 확인하기 위한 후속 작업이다.

기존 스펙들은 봉고차, 화물, 단말기, 종이문, 위협 AI, 메시 무결성을 개별적으로 닫았다. 하지만 현재 증빙 이미지는 실제 맵 카메라가 아니라 별도 소품 배치에 가깝고, PlayMode 스모크 테스트도 경로 이동과 상호작용 체감 증거가 약하다. 이 스펙은 실제 씬에서 "봉고차 내부 -> 숲길 -> 대문 -> 마당/본채 -> 신당 -> 화물 적재/복귀/정산 -> 위협 출현" 흐름을 더 직접적으로 증명한다.

## Requirement 1: 실제 씬 기반 스크린샷 증빙

**User Story:** 개발자로서, 구현된 맵과 UI가 실제 플레이 화면에서 어떻게 보이는지 자동 스크린샷으로 확인하고 싶다.

### Acceptance Criteria

1. WHEN 내부 캡처 명령이 실행되면 THEN `KHorror_Main.unity` 실제 씬을 열어야 한다.
2. WHEN 캡처가 완료되면 THEN `Artifacts/Screenshots/real-scene-playflow` 아래에 봉고차 내부, 숲길, 대문, 마당/본채, 신당/위협, 적재/정산 화면이 각각 PNG로 저장되어야 한다.
3. WHEN 캡처가 완료되면 THEN 각 PNG는 빈 이미지가 아니며 최소 파일 크기 기준을 통과해야 한다.
4. WHEN 리포트가 생성되면 THEN 각 스크린샷의 파일명, 바이트 크기, 촬영 기준 오브젝트, 현재 커밋 SHA를 포함해야 한다.
5. IF 실제 씬의 필수 촬영 기준 오브젝트가 없다면 THEN 캡처는 조용히 성공하지 않고 실패해야 한다.

## Requirement 2: 실제 씬 PlayMode 루프 강화

**User Story:** 개발자로서, 테스트가 단순 도메인 호출만 하지 않고 실제 씬 오브젝트와 상호작용 라벨, 위치 전환, 화물 시각화를 함께 검증하기를 원한다.

### Acceptance Criteria

1. WHEN PlayMode 루프 테스트가 시작되면 THEN 실제 `KHorror_Main` 씬에서 플레이어, 단말기, 대문 포털, 아이템, 귀환 봉고, 화물 홀드를 찾아야 한다.
2. WHEN 봉고차 내부 단말기를 바라보는 상태를 만들면 THEN `PlayerInteractor`의 현재 프롬프트가 단말기 조작 라벨을 표시해야 한다.
3. WHEN 대문 상호작용이 실행되면 THEN 플레이어는 대문 안쪽 스폰으로 이동하고 대문 양옆으로 우회하지 않아도 내부 루트에 있어야 한다.
4. WHEN 실제 씬 아이템을 획득하면 THEN 1인칭 손 오브젝트가 생성되어 시야 전면 하단을 가려야 한다.
5. WHEN 귀환 봉고 안에서 `G` 적재와 `E` 재픽업을 수행하면 THEN `VanCargoHold`의 수량/가치와 손 오브젝트가 즉시 동기화되어야 한다.
6. WHEN 허브로 복귀 후 단말기 정산이 실행되면 THEN 허브 단말기 UI/피드백은 적재 가치와 정산 결과를 반영해야 한다.

## Requirement 3: 최고 위협 단계 체감 강화

**User Story:** 플레이어로서, 신당의 최고 가치 물건을 훔쳤을 때 단순 숫자 상승이 아니라 실제 내부 귀신 출현과 압박이 느껴지기를 원한다.

### Acceptance Criteria

1. WHEN 신당 최고 가치 아이템을 획득하면 THEN 원한 단계는 최고 단계가 되어야 한다.
2. WHEN grace window가 끝나고 위협 평가가 반복되면 THEN 고택 내부 귀신은 한 명 이상이 아니라 최고 단계 예산에 맞춰 복수로 활성화되어야 한다.
3. WHEN 플레이어가 숲 영역에 있고 위협 단계가 높다면 THEN 도깨비도 복수 활성화될 수 있어야 한다.
4. WHEN 귀신이 활성화되면 THEN 귀신 actor는 고택 내부 territory에 머물고 대문 밖 숲으로 나오지 않아야 한다.
5. WHEN 위협 actor가 활성화되면 THEN 렌더러, 콜라이더, 오디오 오클루전 컴포넌트가 함께 존재해야 한다.

## Requirement 4: 작업 단위 검증과 푸시

**User Story:** 개발자로서, 자는 동안 진행된 작업도 Mac에서 이어받을 수 있도록 작게 커밋되고 원격에 올라가기를 원한다.

### Acceptance Criteria

1. WHEN 각 Task가 끝나면 THEN 관련 RED/GREEN 테스트를 실행해야 한다.
2. WHEN 구현이 끝나면 THEN 전체 EditMode와 PlayMode 테스트를 실행해야 한다.
3. WHEN 검증이 끝나면 THEN `git diff --check`를 실행해야 한다.
4. WHEN 검증이 통과하면 THEN 논리적 단위별로 커밋하고 `origin/unity-conversion`으로 푸시해야 한다.
5. WHEN 테스트 XML이나 임시 로그가 생기면 THEN 필요한 리포트/스크린샷 외에는 커밋하지 않아야 한다.

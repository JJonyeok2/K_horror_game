# Requirements Document

## 개요

현재 Unity 버전은 봉고 허브, 고택 이동, 화물 적재, 쿼터/런 타이머, 사망 복구까지 연결되어 있다. 하지만 한국형 호러만의 선택지는 아직 플레이어가 반드시 체감해야 하는 런 의사결정으로 올라오지 못했다. `PaperDoorInteraction`과 부적 아이템은 존재하지만, player-driven 증빙 루프는 부적을 챙기거나 종이문을 봉인하지 않아도 신당 아이템을 훔치고 귀환할 수 있다.

이 Spec은 `아이템 가치 판단 -> 부적 확보 -> 종이문 봉인/찢기 선택 -> 귀신 추격 차단 -> 신당 고가치 아이템 회수`로 이어지는 한국형 기믹 수직 슬라이스를 구현한다. 목표는 플레이어가 단순히 가장 비싼 물건만 집는 것이 아니라, 부적과 종이문을 생존 자원으로 판단하고 실제 런 경로에서 사용하게 만드는 것이다.

Godot 코드는 계속 참고 전용이다. 구현은 `Unity_Migration/KHorrorUnity` 내부 Unity C# 코드, 테스트, 씬 생성기, 증빙 산출물에 한정한다.

## Requirement 1: 아이템 가치/위험 판단 UI

**User Story:** 플레이어로서, 물건을 줍기 전에 가치, 무게, 손 슬롯, 원한 상승 위험을 보고 판단하고 싶다.

### Acceptance Criteria

1. WHEN 플레이어가 아이템을 바라보면 THEN 중앙 하단 프롬프트 또는 보조 설명에 아이템 이름뿐 아니라 가치, 무게, 손 슬롯, 원한 상승량이 표시되어야 한다.
2. WHEN 아이템이 부적 태그를 가지면 THEN 프롬프트는 해당 아이템이 종이문 봉인에 사용할 수 있음을 알려야 한다.
3. WHEN 아이템이 신당/고위험 태그를 가지면 THEN 프롬프트는 높은 원한 위험을 명확히 표시해야 한다.
4. WHEN 봉고 단말기 또는 HUD가 계약 상태를 보여주면 THEN 현재 쿼터 부족분과 함께 “추가 루팅 필요” 상태가 읽혀야 한다.
5. IF 플레이어의 손 슬롯이나 무게가 부족하면 THEN 거절 사유는 기존 `Hands full`보다 구체적으로 손 슬롯 또는 무게 부족을 표시해야 한다.

## Requirement 2: 부적을 생존 자원으로 만들기

**User Story:** 플레이어로서, 부적을 챙기면 아이템 슬롯을 차지하지만 귀신 추격을 막을 수 있는 선택지가 생기길 원한다.

### Acceptance Criteria

1. WHEN 플레이어가 부적 아이템을 획득하면 THEN 인벤토리/손 표시에서 부적임을 구분할 수 있어야 한다.
2. WHEN 플레이어가 온전한 종이문을 부적을 든 상태로 상호작용하면 THEN 부적은 소모되고 종이문은 일정 시간 `Sealed` 상태가 되어야 한다.
3. WHEN 종이문이 `Sealed` 상태이면 THEN 귀신은 해당 문을 통과하거나 파괴하지 못하고 추격 상태를 멈추거나 우회해야 한다.
4. WHEN 봉인 시간이 끝나면 THEN 문은 다시 `Intact` 상태로 돌아가고 이후 찢기/파괴가 가능해야 한다.
5. IF 플레이어가 부적 없이 종이문을 상호작용하면 THEN 문은 찢어지고 귀신 시야/추격 경로가 열려야 한다.

## Requirement 3: 종이문 선택의 위험 피드백

**User Story:** 플레이어로서, 종이문을 찢는 행동이 단순 통로 개방이 아니라 위험을 감수하는 행동임을 알고 싶다.

### Acceptance Criteria

1. WHEN 플레이어가 종이문을 찢으면 THEN 짧은 피드백 메시지와 소리/위협 cue가 발생해야 한다.
2. WHEN 종이문이 찢어지면 THEN `BlocksLineOfSight`가 false가 되어 귀신이 문 너머 플레이어를 인식할 수 있어야 한다.
3. WHEN 귀신이 온전한 종이문을 공격하면 THEN 문은 먼저 찢어지고 그 다음 tick부터 통과/추격이 가능해야 한다.
4. WHEN 귀신이 봉인된 문을 만나면 THEN 문은 피해를 받지 않고 귀신은 해당 문 뒤로 지나가지 않아야 한다.
5. IF 플레이어가 신당 아이템을 훔친 뒤 봉인 문 뒤로 도망치면 THEN 최고 위협 상태에서도 최소 1회의 추격 차단이 증명되어야 한다.

## Requirement 4: 실제 런 증빙과 스크린샷

**User Story:** 개발자로서, 수동 테스트 없이도 부적/종이문 선택이 실제 `KHorror_Main` 흐름에 들어왔는지 스크린샷과 테스트로 확인하고 싶다.

### Acceptance Criteria

1. WHEN player-driven folklore proof가 실행되면 THEN 실제 `KHorror_Main` 씬을 사용해야 한다.
2. WHEN 증빙 루프가 시작되면 THEN 플레이어는 봉고에서 고택으로 이동하고, 부적 아이템을 먼저 획득해야 한다.
3. WHEN 신당 아이템 탈취 후 귀신 위협이 활성화되면 THEN 플레이어는 종이문을 부적으로 봉인해 추격을 차단해야 한다.
4. WHEN 증빙 캡처가 생성되면 THEN `Artifacts/Screenshots/folklore-decision-loop` 아래 최소 5개 PNG와 `Artifacts/Reports/folklore-decision-loop-proof.md`가 생성되어야 한다.
5. WHEN 리포트가 생성되면 THEN 커밋 SHA, 부적 획득 여부, 봉인 문 상태, 귀신 차단 여부, 화물 가치, 쿼터 상태, PNG 크기가 기록되어야 한다.

## Requirement 5: 작업 단위 검증과 원격 푸시

**User Story:** 개발자로서, 각 기능 단위가 작게 검증되고 원격에 누적되어 Mac/Windows에서 이어 작업 가능하길 원한다.

### Acceptance Criteria

1. WHEN 각 Task 구현을 시작하면 THEN RED 테스트를 먼저 작성하고 실패 원인을 확인해야 한다.
2. WHEN 각 Task 구현이 끝나면 THEN 대상 EditMode/PlayMode 테스트와 관련 회귀 테스트를 실행해야 한다.
3. WHEN Unity 테스트가 30초 이상 응답하지 않으면 THEN 프로세스를 종료하고 테스트 범위를 분할해야 한다.
4. WHEN 검증이 끝나면 THEN `git diff --check`를 실행해야 한다.
5. WHEN 논리 단위가 끝나면 THEN 코드, 문서, 산출물을 가능한 작게 나누어 `origin/unity-conversion`에 푸시해야 한다.

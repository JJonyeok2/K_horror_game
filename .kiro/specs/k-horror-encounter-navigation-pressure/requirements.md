# Requirements Document

## Introduction

현재 Unity 이관본은 봉고차 출발, 고택 진입, 신당 아이템 회수, 봉고 복귀, 화물 적재/정산 흐름까지 이어진다. 하지만 몬스터가 플레이어의 동선을 바꾸게 만들거나, 신당 탈취 후 돌아오는 길에서 "어느 길로 도망칠지"를 강제하는 압박이 약하다. 이 Spec은 고택 내부와 숲길을 route graph로 명시하고, 위협 단계와 플레이어 진행 상황에 따라 귀신/도깨비가 길목을 압박하도록 만드는 것을 목표로 한다.

## Requirements

### Requirement 1. 루트 위협 그래프

**User Story:** 플레이어로서, 신당까지 가는 길과 돌아오는 길이 단순한 빈 공간이 아니라 위험도가 다른 선택지로 구성되기를 원한다.

#### Acceptance Criteria

1. WHEN 씬 또는 테스트가 루트 그래프를 요청하면 THEN 봉고, 숲길, 대문, 마당, 본채, 종이문, 후원, 신당, 복귀 지점에 해당하는 route node가 존재해야 한다.
2. WHEN 신당까지의 주요 경로를 검사하면 THEN 봉고에서 신당까지 적어도 7개 이상의 연결된 route segment를 통과해야 한다.
3. WHEN route node가 side/choke/paper-door/extraction/shrine 태그를 가진 경우 THEN 테스트에서 해당 태그와 연결성이 검증되어야 한다.
4. WHEN 본채 옆이나 맵 가장자리의 빈 공간을 통해 신당으로 우회하려는 경로를 검사하면 THEN route graph상 유효 경로로 인정되지 않아야 한다.
5. WHEN `KHorror_Main` 씬을 생성하거나 로드하면 THEN route node marker와 route debug 정보가 테스트에서 발견 가능해야 한다.

### Requirement 2. 위협 페이싱 디렉터

**User Story:** 플레이어로서, 아이템을 훔친 직후 억지 즉사나 즉시 스폰이 아니라, 읽을 수 있는 짧은 유예 후 점점 압박이 커지기를 원한다.

#### Acceptance Criteria

1. WHEN 플레이어가 신당 아이템을 집은 직후 grace window 안에 있으면 THEN ThreatDirector는 공격형 스폰 대신 cue-only 또는 none을 반환해야 한다.
2. WHEN 플레이어가 신당 탈취 후 본채/후원/마당 복귀 route segment를 통과하면 THEN segment별 cooldown을 고려해 의미 있는 압박 event가 최대 1회씩 선택되어야 한다.
3. WHEN 플레이어가 화물을 들고 복귀 중이면 THEN 동일 위협 단계라도 일반 접근 phase보다 높은 압박 profile이 선택되어야 한다.
4. WHEN 활성 몬스터 수가 budget에 도달하면 THEN 추가 스폰 대신 directional cue 또는 none을 반환해야 한다.
5. WHEN 플레이어 territory가 숲이면 THEN 귀신은 스폰되지 않고, estate interior이면 THEN 도깨비가 고택 내부로 들어오지 않아야 한다.

### Requirement 3. 몬스터 route behavior

**User Story:** 플레이어로서, 귀신과 도깨비가 단순히 직선으로 따라오는 것이 아니라 길목을 막거나, 문 너머에서 압박하거나, 우회 선택을 강요하기를 원한다.

#### Acceptance Criteria

1. WHEN 귀신이 고택 내부에서 플레이어를 추적하면 THEN 가장 가까운 route node 또는 intercept node를 기준으로 stalk/intercept/attack 의도를 계산해야 한다.
2. WHEN 봉인된 종이문이 귀신과 플레이어 사이에 있으면 THEN 귀신은 문을 통과하지 못하고 대체 route intent 또는 blocked intent를 가져야 한다.
3. WHEN 종이문이 찢어진 상태이면 THEN 귀신은 line-of-sight를 유지하거나 추적 route를 재개할 수 있어야 한다.
4. WHEN 도깨비가 숲 route에서 활성화되면 THEN estate interior로 진입하지 않고 숲 side route나 대문 앞 길목을 lure/block 의도로 압박해야 한다.
5. WHEN 각 몬스터 intent를 테스트하면 THEN 플레이어에게 적어도 두 가지 대응(우회, 봉인, 대기, 후퇴, 질주 중 하나)이 기록되어야 한다.

### Requirement 4. 내비게이션 위험 피드백과 증빙

**User Story:** 플레이어로서, 위험이 어디서 오는지 완전히 설명되지는 않더라도 방향성 있는 소리/시야/텍스트 cue를 통해 판단할 수 있기를 원한다.

#### Acceptance Criteria

1. WHEN route pressure event가 발생하면 THEN cue label, source node, threat intent가 기록되어야 한다.
2. WHEN 위협이 벽/종이문 너머에 있으면 THEN 기존 audio occlusion과 연결되는 blocked/behind-door cue가 선택되어야 한다.
3. WHEN 도깨비가 숲에서 lure를 걸면 THEN 숲 방향 cue가 나오되 고택 내부 귀신 cue와 혼동되지 않아야 한다.
4. WHEN PlayMode proof가 실행되면 THEN 신당 탈취, route 압박, 플레이어 선택, 봉인/우회, 복귀, 화물 보존 상태가 리포트에 기록되어야 한다.
5. WHEN proof capture가 완료되면 THEN PNG 스크린샷과 markdown report가 `Artifacts` 아래 생성되어야 한다.

### Requirement 5. 작업/검증/푸시 규칙

**User Story:** 개발자로서, 긴 작업이 밤새 진행되더라도 각 변경이 추적 가능하고 깨진 상태로 원격에 남지 않기를 원한다.

#### Acceptance Criteria

1. WHEN 각 Task의 코드 변경이 끝나면 THEN 관련 테스트, `git diff --check`, commit, push가 Task 내부 논리 단위별로 수행되어야 한다.
2. WHEN 문서 체크박스가 갱신되면 THEN 코드 커밋과 별도 문서 커밋으로 나누어 push해야 한다.
3. WHEN Unity 테스트가 30초 이상 로그 진행 없이 멈추면 THEN 프로세스를 종료하고 로그를 분석해야 한다.
4. WHEN 이번 Spec의 모든 Task가 완료되면 THEN Unity Editor를 열고 작업을 중단해야 한다.

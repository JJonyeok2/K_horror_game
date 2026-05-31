# Design Document

## 개요

이 스펙은 현재 Unity 버전의 봉고 허브, 고택 이동, 화물 적재, 즉시 정산 흐름 위에 `계약/하루/런 타이머/사망 실패` 레이어를 얹는다. 목표는 플레이어가 고택에 들어갈 때 시간 압박을 받고, 죽거나 귀환했을 때 결과가 남으며, 봉고 단말기에서 현재 계약 상황을 즉시 판단할 수 있게 만드는 것이다.

Godot 프로젝트는 참고 전용이다. 구현은 `Unity_Migration/KHorrorUnity` 내부 C# 코드, Unity 테스트, 씬 생성기, 증빙 산출물에 한정한다.

## 구조

### ContractRunState

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Domain/ContractRunState.cs`

- 순수 C# 도메인 상태로 둔다.
- `CurrentDay`, `DaysRemaining`, `RunSecondsRemaining`, `IsRunTimerActive`, `IsWarning`, `CompletedContracts`, `FailedContracts`, `LastRunResult`를 가진다.
- `StartEstateRun(durationSeconds)`, `TickRun(deltaSeconds)`, `EndRun(result)`, `CloseDay(quotaReached)`, `StartNextContract(nextQuota)` API를 제공한다.
- Unity `Time.deltaTime`에 직접 의존하지 않아서 EditMode 테스트로 빠르게 검증할 수 있게 한다.

### GameLoopController 통합

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/GameLoopController.cs`

- `ContractRunState`를 소유한다.
- 봉고에서 고택으로 이동 완료 시 런 타이머를 시작한다.
- 봉고 귀환 또는 허브 복귀 시 런 타이머를 멈추고 런 결과를 기록한다.
- 타이머가 경고 임계값 아래로 내려가면 HUD/단말기/위협 연출을 경고 상태로 갱신한다.
- 타이머가 0이 되면 원한/위협 평가를 강화하고, 귀환 전까지 압박 상태를 유지한다.
- 허브 즉시 정산은 유지하되, 정산 결과가 `QuotaTracker`와 `ContractRunState`에 함께 반영되게 한다.

### PlayerDamageReceiver 사망 이벤트

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Player/PlayerDamageReceiver.cs`

- 체력이 0이 되는 순간 `Downed` 이벤트를 발생시킨다.
- 중복 사망 처리를 막기 위해 이미 downed 상태인 경우 추가 이벤트를 내지 않는다.
- `ResetHealth()`는 사망 복귀 후 체력과 downed 상태를 함께 초기화한다.

### 플레이어 입력/상호작용 제한

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Player/UnityPlayerController.cs`

- downed 상태에서는 이동, 점프, 스프린트, 드롭 입력이 제한된다.
- 이미 테스트용 manual input 진입점이 있으므로 실제 이동 로직과 동일한 경로에서 제한이 적용되게 한다.

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Interaction/PlayerInteractor.cs`

- downed 상태 또는 런 실패 처리 중에는 `E` 상호작용이 실행되지 않게 한다.
- 중앙 하단 프롬프트는 사망/복귀 상태일 때 현재 결과 메시지로 대체될 수 있다.

### 화물 손실과 봉고 적재 보존

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Interaction/VanCargoHold.cs`

- 봉고 안에 이미 적재된 화물은 플레이어 사망 후에도 유지된다.
- 정산하지 않은 적재 화물은 다음 런 출발 전까지 재픽업/정산 가능한 상태로 남는다.

`Inventory` / `VanCargoItem`

- 플레이어가 손에 들고 있던 아이템은 사망 시 고택 현장에 떨어지거나 손실 처리된다.
- 이 스펙에서는 우선 deterministic 테스트를 위해 `DropOnDeath`를 기본값으로 두고, 손실은 향후 난이도 옵션으로 확장한다.

### HUD와 봉고 단말기

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/UI/HudPresenter.cs`

- 남은 런 시간, 경고 상태, 사망/복귀 결과 메시지를 표시한다.
- 타이머가 꺼진 허브 상태에서는 시간 UI를 숨기거나 안전 상태로 표시한다.

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/UI/VanTerminalController.cs`

- `Day`, `Days Remaining`, `Quota`, `Recovered`, `Loaded Cargo Value`, `Last Run Result`를 표시한다.
- 정산 성공/실패, 계약 성공/실패 피드백을 타이핑 효과 또는 상태 메시지로 보여준다.

### ThreatDirector 연동

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Domain/ThreatDirector.cs`

- 런 시간이 0이 된 경우 위협 평가 가중치를 올리는 hook을 추가한다.
- 신당 최고 가치 아이템 탈취로 최고 위협이 된 상태에서는 timeout이 추가 스폰/패턴 강화로 이어진다.

`RuntimeThreatSpawner`

- 타이머 timeout 또는 downed 직전 압박 상태에서 실제 귀신 actor가 보이도록 spawn evaluation을 강제할 수 있는 테스트 가능한 진입점을 둔다.

### ContractRunProofCapture

`Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Editor/KHorrorContractRunProofCapture.cs`

- 실제 `KHorror_Main.unity` 기반 증빙을 생성한다.
- 산출물:
  - `Artifacts/Screenshots/contract-run-loop/01-van-contract-terminal.png`
  - `02-estate-run-timer-warning.png`
  - `03-timeout-threat-escalation.png`
  - `04-player-downed-feedback.png`
  - `05-return-hub-cargo-preserved.png`
  - `Artifacts/Reports/contract-run-loop-proof.md`
- 리포트에는 커밋 SHA, 일차, 남은 일수, 런 시간, 체력, 적재 가치, 쿼터 상태, PNG 크기를 기록한다.

## 검증 전략

- 각 Task는 RED 테스트를 먼저 만들고 실패 이유를 확인한다.
- 도메인 로직은 EditMode 테스트로 빠르게 검증한다.
- 실제 흐름은 PlayMode 테스트에서 `KHorror_Main` 씬을 열어 검증한다.
- Unity 프로세스나 테스트가 30초 이상 응답하지 않으면 해당 실행을 종료하고 테스트 범위를 분할한다.
- 각 논리 단위마다 `git diff --check`를 실행하고, 작은 커밋으로 `origin/unity-conversion`에 푸시한다.

## 리스크와 대응

- 런 타이머가 기존 이동/정산 흐름과 충돌할 수 있다. 타이머는 `GameLoopController`의 scene/map state에 종속시키고, 허브에서는 항상 비활성화한다.
- 사망 처리에서 플레이어 입력을 과하게 막으면 테스트 하네스도 막힐 수 있다. 복귀/리셋용 테스트 API는 GameLoopController에 두고, 실제 플레이 입력만 제한한다.
- 적재 화물 보존과 손 아이템 드롭이 섞일 수 있다. 봉고 적재 리스트와 플레이어 인벤토리는 서로 다른 소유권으로 취급하고 이벤트로만 연결한다.
- UI 텍스트가 다시 화면 밖으로 나갈 수 있다. 단말기와 HUD는 월드 텍스트가 아니라 Canvas/UI 컴포넌트 기준으로 검증한다.

## 비범위

- Godot `.gd`, `.tscn`, `project.godot` 수정은 하지 않는다.
- 새 상점 행성이나 별도 정산소 맵 추가는 하지 않는다.
- 멀티플레이, 세이브 파일, 절차 생성 맵은 이 스펙 범위가 아니다.
- 최종 빌드 패키징은 이 스펙 범위가 아니다.

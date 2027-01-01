# Design Document

## 개요

귀환 후 계약 경제는 `GameLoopController`가 모든 선택을 자동 우선순위로 실행하던 흐름을 명시적인 단말기 명령 모델로 바꾼다. `BongoRunStateMachine`은 맵 이동 상태를 계속 담당하고, 계약/쿼터/화물 선택은 Unity 런타임의 별도 값 객체와 컨트롤러 메서드로 분리한다.

## 구조

### Terminal Command Model

새 파일: `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Domain/VanTerminalCommand.cs`

- `VanTerminalCommandType`: `ReviewCargo`, `SellAllCargo`, `SellSelectedCargo`, `EndDay`, `DepartOrReturn`.
- `VanTerminalCommand`: 단말기 선택지의 타입, 라벨, 가능 여부, 비활성 사유, 표시 우선순위를 담는 순수 C# 값 객체.
- 테스트에서 Unity 오브젝트 없이 가능한 선택지 목록을 검증할 수 있도록 문자열 생성과 상태 판단을 단순하게 유지한다.

### GameLoopController Command API

수정 파일: `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/GameLoopController.cs`

- `AvailableTerminalCommands()`를 추가해 현재 맵, 이동 상태, 화물, 쿼터, 남은 일수에 따른 선택지를 반환한다.
- `ExecuteTerminalCommand(VanTerminalCommandType commandType)`를 추가해 명시적인 선택만 실행한다.
- 기존 `OperateBongoTerminal()`은 호환성을 위해 남기되, 적재 화물이 있을 때 자동 정산하지 않고 `ReviewCargo` 피드백을 띄운다.
- `EndContractDay()`는 쿼터 부족 상태에서도 `Contract.CloseDay(Quota)`를 호출하고 결과 피드백을 남긴다.

### Cargo Manifest and Selective Sale

수정 파일:
- `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/Interaction/VanCargoHold.cs`
- `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/GameLoopController.cs`

`VanCargoHold`에 선택 정산용 API를 추가한다.

- `CargoManifestText()`는 단말기에 표시할 항목별 이름/가치/무게/손 슬롯 텍스트를 만든다.
- `TryConsumeCargo(VanCargoItem cargoItem, out int value)`는 해당 화물만 제거하고 가치를 반환한다.
- `TryConsumeCargoAt(int index, out int value, out string cargoName)`은 테스트와 단말기 명령에서 안정적으로 쓸 수 있는 인덱스 기반 선택 정산을 제공한다.

### Van Terminal UI

수정 파일: `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Migration/CoreLoop/Scripts/Runtime/UI/VanTerminalController.cs`

- 본문에 가능한 선택지와 비활성 사유를 표시한다.
- 화물 목록이 있으면 이름/가치/무게/손 슬롯을 표시한다.
- 남은 일수, 부족분, 부채, 실패 횟수, 치명 실패 경고를 표시한다.
- 기존 타자 효과와 상태 색상은 유지한다.

### Proof Capture

새 파일: `Unity_Migration/KHorrorUnity/Assets/KHorrorGame/Editor/KHorrorPostReturnContractEconomyProofCapture.cs`

- 런타임 오브젝트를 구성해 단말기 선택 상태를 스크린샷으로 캡처한다.
- 산출물:
  - `Unity_Migration/KHorrorUnity/Artifacts/Screenshots/post-return-contract-economy/01-return-terminal-review.png`
  - `02-selective-sale-kept-cargo.png`
  - `03-under-quota-end-day-debt.png`
  - `04-quota-cleared-next-contract.png`
  - `Unity_Migration/KHorrorUnity/Artifacts/Reports/post-return-contract-economy-proof.md`

## 검증 전략

- Task 1은 `GameLoopControllerTests`와 `VanTerminalControllerTests`에 RED 테스트를 추가한다.
- Task 2는 `ContractRunStateTests`와 `GameLoopControllerTests`에서 쿼터 부족 하루 마감/부채/실패를 검증한다.
- Task 3은 `VanCargoHoldTests`와 `GameLoopControllerTests`에서 선택 정산과 보관 지속성을 검증한다.
- Task 4는 `PostReturnContractEconomyProofCaptureTests`로 PNG/리포트 생성 여부와 핵심 텍스트를 검증한다.
- 마지막에는 전체 EditMode, 전체 PlayMode, `git diff --check`를 실행한다.

## 비범위

- 새 외부 에셋 다운로드는 하지 않는다.
- Godot `.tscn` 또는 `.gd` 파일은 수정하지 않는다.
- AI 경로 압박 고도화는 다음 Spec 후보로 남긴다.
- 실제 키보드로 단말기 메뉴를 조작하는 완전한 터미널 CLI는 이번 Spec에 포함하지 않는다.

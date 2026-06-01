# Design

## Overview

이번 Spec은 새 게임 루프를 발명하지 않고, 이미 동작하는 Unity 회수 루프를 플레이어 시점에서 덜 테스트용처럼 보이게 만드는 표현 레이어다. 핵심은 `UnityPlayerController`의 held-view, `KHorrorBootstrapSceneBuilder`의 봉고/위협 프롭 생성, proof capture의 카메라 장면을 함께 다듬어 "들고, 싣고, 다시 들고, 도망치고, 정산하는" 흐름을 한 번에 증명하는 것이다.

## Architecture

### First-Person Prop Presenter

현재 손 시야 가림은 `UnityPlayerController`가 들고 있는 `ArtifactDefinition`에 맞춰 프롭을 생성한다. 이 레이어를 `FirstPersonHeldArtifactView` 성격으로 분리하거나 기존 controller helper를 작게 정리해 다음을 보장한다.

- 소형 아이템: 좌/우 손 anchor에 낮은 높이, 좁은 폭, 어두운 재질로 표시
- 대형/신당 아이템: 양손 중앙 anchor에 넓은 프롭을 표시하되 투박한 흰 평면 금지
- 프롬프트: `HudPresenter`/`PlayerInteractor`가 중앙 하단 문구를 유지하고 held prop보다 앞서 읽히게 함
- 테스트: 프롭 크기, 재질 색, 위치, prompt overlap guard를 EditMode에서 검증

### Bongo Interior and Cargo Bay

봉고는 `KHorrorBootstrapSceneBuilder`가 생성하는 허브/귀환 차량 구조를 유지하되 내부 표현을 더 명확하게 한다.

- 터미널은 `VanTerminalController`/`BongoMonitorDisplay`가 표시하는 값과 연결된 화면 패널로 유지
- 적재 구역은 invisible trigger만 남기지 않고 열린 적재 공간, 슬롯, cargo item 프롭이 보이게 구성
- `VanCargoHold`는 이미 물리 cargo item과 재픽업 API를 소유하므로 기능보다 배치/표시 증명을 강화

### Threat Silhouette Layer

`RuntimeThreatSpawner`가 ghost/dokkaebi actor를 활성화할 때 기본 collider 외에 시각 실루엣 child를 보장한다.

- Ghost: 반투명 흰/푸른 한복 판, 긴 머리 그림자, 낮은 point light 또는 rim 색
- Dokkaebi: 숲 전용 마스크/장승형 얼굴, 낮은 붉은/녹색 눈빛
- 기존 territory rule, damage, route intent, audio occlusion은 유지
- 테스트는 renderer 수, material color/alpha, territory 제한, stage 5 active count를 검증

### Proof Capture

새 proof capture는 기존 `PlayerDrivenRunProofCapture` 패턴을 따라 6장 이상을 생성한다.

1. 봉고 단말기와 열린 cargo bay
2. 들고 있는 작은 회수품
3. 신당 최고 가치 아이템 양손 시야 가림
4. 귀신 실루엣 contact
5. 숲 도깨비 route block/lure
6. 봉고 적재/재픽업/정산 결과

## Testing

- TDD로 각 Task의 실패 테스트를 먼저 작성한다.
- EditMode: held view, bongo/cargo scene integrity, threat visual child, proof report 생성 검증
- PlayMode: player-driven 루프가 여전히 이동/위협/화물/정산을 통과하는지 검증
- Visual proof: PNG 파일 크기, 리포트 내용, 주요 cue 포함 여부를 자동 검증하고 이미지도 수동 확인한다.

## Non-Goals

- 완전한 AAA급 모델링이나 외부 에셋 다운로드는 이번 Spec 범위가 아니다.
- 새 맵 구조나 새 경제 시스템은 만들지 않는다.
- 기존 Godot 파일은 참조만 하며 수정하지 않는다.

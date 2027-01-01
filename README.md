# 마흔여덟

정전된 지하철 대피소를 배경으로 한 1인칭 3D 웹 공포 게임입니다. 설치 없이 브라우저에서 합니다.

- 플레이: https://jjonyeok2.github.io/K_horror_game/
- PC: WASD 걷기, Shift 달리기, 마우스로 둘러보기, E 말 걸기와 숨기, F 손전등, 클릭 사격(한 번에 세 발), R 장전, 스페이스 구르기, H 수첩(멈추고 공략 보기)
- 모바일: 왼쪽 아래를 밀어 걷고, 나머지 화면을 끌어 둘러보기. 시작하면 전체 화면으로 바뀝니다. 아이폰은 사파리 공유 버튼의 "홈 화면에 추가"로 열면 전체 화면이 됩니다

갑자기 나타나는 화면과 큰 소리가 있습니다.

## 구성

- 페이즈 1, 점호: 사라진 사람들 사이에서 퓨즈를 찾고 진짜 사람을 가려낸다
- 페이즈 2, 철책 안: 눈 내리는 부대 마당에서 객귀가 줄로 부리는 사람들을 상대하고, 마지막에 객귀를 잡는다

## 파일

| 파일 | 내용 |
|---|---|
| index.html | 게임 전체 코드. 난이도는 페이즈 1은 `CFG`, 페이즈 2는 `FX`에서 바꿉니다 |
| gaekgwi.glb | 괴물 객귀 |
| platform.glb | 승강장과 방폭문 |
| moon.glb, bae.glb, ji.glb | 문소현, 배순자, 유지호 |
| oh.glb | 군인 오세진 |
| c1.glb ~ c6.glb | 배경 피난민 |
| yard.glb | 철책 안 마당, 트럭, 드럼통 |
| w1.glb ~ w4.glb | 끌려온 사람들(뼈대와 동작 포함) |
| bmoon.glb, bbae.glb, bji.glb | 씌인 사람 셋(뼈대와 동작 포함) |
| arms.glb | 땅에서 솟는 팔 |
| app.webmanifest, icon-*.png | 휴대폰 홈 화면에 추가할 때 쓰는 정보 |
| iris_g.jpg, iris_h.jpg | 객귀가 든 홍채, 사람 홍채 |

로컬에서 볼 때는 이 폴더에서 `python -m http.server`를 켜고 `http://localhost:8000`을 엽니다.

## 출처

- three.js r170 (MIT)
- 인물, 머리, 나머지 의상: MakeHuman, MPFB 에셋 (CC0)
- 의상: Mindfront (CC BY 4.0), punkduck (CC BY 3.0), Elvaerwyn (CC BY), 일부 수정
- 객귀의 바탕 모델: Adobe Mixamo

기존 회수 생존 게임(Unity)은 `main` 브랜치에 있습니다.

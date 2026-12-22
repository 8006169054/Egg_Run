# 알을 되찾아라 (Egg_Run)

우리 아이가 할 안드로이드 알 훔치기 게임. Unity `6000.7.1f1`, C#, 가로 화면 전용. APK로 직접 설치한다.
사용자와는 한국어로, 쉬운 말로 이야기한다.

## 꼭 지킬 것

- **APK 빌드는 요청할 때만** 한다. GitHub 올리기도 요청할 때만 한다. "apk 배포해주세요" = APK 빌드 + GitHub 올리기.
- 커밋 메시지에 `Co-Authored-By:`·`Claude-Session:` 줄을 넣지 않는다.
- 게임을 바꾸면 `게임 스토리보드.md`도 고치고, 똑같이 `docs/Egg-Storyboard.md`에 복사한다.
- 게임 속 말은 "친구"가 아니라 "펫"이다. 여러 명이 함께 하는 기능은 넣지 않는다.
- 플레이어 캐릭터와 펫 모델은 Codex가 만든다: `MagicDolls.cs` `ArtMore.cs` `Usagi.cs` `ForestHeroes.cs` `ChiikawaHeroes.cs` `RunCycle.cs`. 요청 없이 고치지 않는다.
- 저장소는 공개다. 비밀번호, 서명 키(`debug.keystore`), 이메일을 올리지 않는다.
- 코드는 가장 짧고 단순하게. 규칙(돈, 확률, 시간)을 바꾸면 `Rules.SelfCheck`에 확인을 더한다.

## 구조

장면 파일도 그림 파일도 없다. 모델, 화면, 소리를 모두 코드로 만든다. `Main.unity`는 빌드할 때 빈 장면으로 생긴다.

| 파일 | 내용 |
|---|---|
| `Assets/Rules.cs` | 저장 데이터(`Save`)와 모든 규칙. Unity 없이도 돌아간다. 옛 저장은 `Upgrade`가 바꾼다 |
| `Assets/Game.cs` | 조작, 카메라, 훔치기, 잡힘, 달리기 훈련, 부화 결과 |
| `Assets/Yard.cs` | 알 둥지, 펫 울타리, 알 깨우기 장면(`UpdateCrack`, `UpdateBorn`) |
| `Assets/Field.cs` | 지역, 장애물, 날씨, 거대 알 작전 |
| `Assets/Screens.cs` | 화면 글자, 버튼, 창(IMGUI, 높이 720 기준). 열린 창 이름은 `panel` |
| `Assets/Art.cs` | 모델을 만드는 도구, 알, 수호자, 지형 |
| `Assets/Resources/*.shader` | `Toon`(모든 모델), `Glow`(알의 빛) |
| `Assets/Editor/Builder.cs` | APK 설정. 배포할 때마다 `bundleVersion`과 `bundleVersionCode`를 올린다 |

## 맥에서 시작하기

1. Unity Hub에서 `6000.7.1f1`을 설치한다. **Android Build Support**와 그 아래 SDK·NDK, OpenJDK도 함께 고른다.
2. APK 빌드: `bash build.sh` → `Builds/egg.apk`. 배포할 때는 저장소 맨 위 `EggRun.apk`로 복사해 올린다.
3. 시험: `bash tools/test.sh -sky` (모드 없이 실행하면 전체, 약 5분). `AT`로 시작하는 줄이 결과이고 화면은 `~/EggRunTest/shots`에 남는다.
   모드: `-sky`(날씨·알 깨우기) `-curve`(휘는 길) `-steal` `-quit` `-income` `-train` `-time` `-pets` `-lucky` `-grade` `-sell` `-lay` `-ui` `-heroes` `-shop` `-walk`.
   전체 시험에 나오는 `region 8 in STUCK`은 시험 도구의 한계이며 게임 오류가 아니다. `-walk`로 따로 확인한다.
4. Unity는 한 번에 하나만 실행한다. 스크립트는 프로젝트를 홈 폴더에 복사해 빌드한다(안드로이드 도구가 한글 폴더에서 실패한다).

맥 스크립트는 윈도우에서 작성해 맥에서는 아직 실행해 보지 않았다. 윈도우에서는 `build.ps1`로 빌드한다.

## 서명 키 (중요)

이미 설치한 게임 위에 업데이트하려면 **같은 서명 키**로 빌드해야 한다. 지금까지의 APK는 윈도우 PC의
`%USERPROFILE%\.android\debug.keystore`로 서명했다. 이 파일을 USB 등으로 맥의 `~/.android/debug.keystore`에 옮긴다.
옮기지 않으면 새 APK가 설치되지 않고, 게임을 지웠다 깔면 저장이 사라진다.

## 지금 상태 (2026-12-22)

올려 둔 `EggRun.apk`는 1.1.0이다. 그 뒤에 소스에만 들어간 것: 구불구불한 길, 눌러서 알 깨우기 장면, 영웅·전설·신화 알의 빛,
맵 전체 날씨, 함께 걷기 창 자동 닫기, 휴대폰 회전 잠금과 상관없는 가로 회전. 다음 배포는 1.2.0 / 코드 3으로 한다.
휴대폰에서 아직 확인하지 못한 것: 가로 회전, 뒤로가기 종료, 화면 속도.

APK 받는 주소: https://github.com/8006169054/Egg_Run/raw/master/EggRun.apk

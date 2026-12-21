# 알 들고 튀어! · Unity 검증 장면

온실 한 구역에서 물빛 알을 집고 수호자를 피해 기지로 돌아오는 3D 검증 장면입니다. 추격 중에는 오른쪽 위 후방 카메라가 약 초당 8회 갱신됩니다. 에셋 스토어 패키지나 게임 서버를 사용하지 않습니다.

## Windows에서 열기

1. Unity Hub를 연 뒤 **Installs → Install Editor**에서 **Unity 6.3 LTS** 편집기를 설치합니다. 기준 버전은 `6000.3.0f1`이며, Windows 실행 스크립트는 기본 Hub 경로에 설치된 다른 6.3 LTS 패치와 `6000.7.1f1`도 찾습니다. 새 편집기로 열면 Unity가 프로젝트 파일을 갱신할 수 있으므로 처음에는 별도의 로컬 복사본을 사용하세요. 재생에는 추가 빌드 모듈이 필요 없습니다.
2. ZIP을 `C:\Users\hmm11199317\git\Egg_Run_Unity` 같은 전용 폴더에 압축 해제하고 `Open-Windows.cmd`를 실행합니다. Unity Hub의 **Add → Add project from disk**에서 `Assets`와 `ProjectSettings`를 포함하는 폴더를 선택해도 됩니다.
3. Unity에서 `Assets/Scenes/Greenhouse.unity`를 연 뒤 **Play (▶)**를 누릅니다.

## macOS에서 열기

1. Unity Hub에서 맥북 칩에 맞는 **Unity 6.3 LTS (6000.3.0f1)** 편집기를 설치합니다.
2. 터미널에서 GitHub의 Unity 브랜치를 받습니다.

   ```bash
   git clone --branch unity-prototype --single-branch https://github.com/8006169054/Egg_Run.git Egg_Run_Unity
   cd Egg_Run_Unity
   bash ./Open-macOS.command
   ```

3. `Assets/Scenes/Greenhouse.unity`를 선택한 뒤 **Play (▶)**를 누릅니다.

Unity를 사용자 지정 위치에 설치한 경우 Unity Hub에서 프로젝트 폴더를 열거나, 실행 스크립트에 `UNITY_EDITOR_PATH` 환경 변수로 편집기 실행 파일 경로를 지정할 수 있습니다. Windows에서는 전체 `Unity.exe` 경로를 `Open-Windows.cmd`의 첫 인자로 전달해도 됩니다. 키보드로 조작하려면 Unity에서 **Game** 탭을 한 번 클릭합니다.

## 확인할 장면

| 동작 | 조작 |
| --- | --- |
| 이동 | 방향키 또는 W·A·S·D |
| 알 집기 | 알 받침대 가까이에서 E |
| 질주 | Shift |
| 점프 | Space |
| 다시 시작 | R 또는 결과 화면의 **다시 달리기** |

알을 집으면 카메라가 귀환 방향으로 돌아섭니다. **오른쪽 위 후방 화면**에서 수호자를 확인하고, 화단을 돌아가거나 낮은 장벽을 뛰어넘어 녹색 기지 바닥의 중앙까지 돌아옵니다. 후방 화면 확인에는 소프트웨어 렌더러보다 GPU가 있는 데스크톱이 알맞습니다.

## 테스트 앱 만들기

Unity 메뉴 **알 들고 튀어!**의 빌드 항목을 사용합니다. 메뉴에서 모듈이 필요하다는 안내가 나오면 Unity Hub의 **Installs → Add Modules**를 확인합니다.

| 대상 | Unity 메뉴 | 출력 |
| --- | --- | --- |
| Windows 64비트 | **Windows 테스트 앱 빌드** | `Builds/Windows/AlDeulgoTwieo.exe` |
| macOS | **macOS 테스트 앱 빌드** | `Builds/macOS/AlDeulgoTwieo.app` |

Windows 빌드를 다른 위치로 옮길 때는 실행 파일과 같은 폴더의 데이터 파일도 함께 복사합니다. 맥북용 빌드 아키텍처는 Unity의 macOS 빌드 프로필에서 지정합니다.

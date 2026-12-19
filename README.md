# Rhythm Cut

마우스로 음반을 자르는 2D 리듬 게임입니다. 음반과 수축하는 원이 겹칠 때 마우스를 가로지르면 됩니다. 마우스 버튼은 누르지 않아도 됩니다.

[플레이 시연 영상](https://youtu.be/nN8xMRmVyFc)

공개 프로젝트는 전용 연습곡과 리듬 컷 레코드 표지를 사용합니다. 영상과 수록곡, 채보가 다릅니다.

## 실행

1. Unity Hub에서 저장소의 루트 폴더를 추가하고 Unity `6000.3.25f1`으로 엽니다.
2. `Assets/Scenes/RhythmCut.unity`를 열고 Play를 누릅니다.
3. 난이도를 고르고 플레이 버튼을 누릅니다. NORMAL은 259개, REMIX는 363개의 판정이 있습니다.

| 조작 | 동작 |
| --- | --- |
| 마우스 이동 | 일반 음반 자르기 |
| 화살표 방향으로 통과 | 방향 음반 자르기 |
| 종이와 안쪽 음반을 한 박 간격으로 통과 | 커버 음반 2단계 자르기 |
| Tab / H | 메뉴에서 난이도 변경 / 도움말 열기 |
| Esc / P | 일시 정지 또는 재개 |

PERFECT는 100점, GOOD은 60점입니다. 난이도별 최고 점수를 저장합니다. 콤보가 이어지면 셰이커, 하이햇, 박수와 스냅이 순서대로 더해집니다. 설정에서 판정을 5ms 단위로 보정할 수 있습니다.

## 프로젝트 구조

| 위치 | 역할 |
| --- | --- |
| `GameManager` | 메뉴, 플레이, 일시 정지, 결과 화면 전환 |
| `AudioManager` | 음원 재생, 박자 기준 시각, 콤보 반주, 효과음 |
| `NoteManager` | 마우스 궤적 수집, 노트 재사용, 절단과 방향 판정 |
| `UIManager` | Canvas의 화면 6개와 공통 버튼, 점수와 판정 표시 |
| `EffectManager` | 절단 파편, 이퀄라이저, 무대와 결과 화면의 연출 |

`Assets/Prefabs`에 화면 6개와 공통 버튼, 음반이 있습니다. 버튼의 위치와 크기는 Canvas 아래 각 버튼의 Rect Transform에서 조정합니다. 타이포그래피와 장식은 `StageCanvas`가 공통 아틀라스로 그리며 Play 모드에서 확인할 수 있습니다.

## 빌드

- Windows에서는 상단 **Rhythm Cut → Build Windows**를 선택하고 `Build/RhythmCut.exe`를 실행합니다.
- 웹에서는 Unity Hub에서 해당 에디터의 Web Build Support를 설치하고 Build Profiles에서 Web으로 전환한 후 **Rhythm Cut → Build Web**을 선택합니다. 웹 모듈이 설치된 Unity `6000.5.6f1`도 사용할 수 있습니다.
- 생성된 `Build/Web` 폴더를 정적 HTTP 서버로 열고 **소리 켜고 시작**을 누릅니다. 웹 빌드는 포함된 연습곡을 사용합니다. 원곡 파일이나 외부 음원 서버가 필요하지 않습니다.

## 제작 자료

- 리듬 컷 연습곡과 채보는 각각 `Assets/Resources/Music/Track.ogg`와 `Assets/Resources/CueSheet.txt`에 들어 있습니다.
- [Octal house-core](https://github.com/octalmusic/octal-samples)의 closed-01과 classic-01을 하이햇, 박수와 판정음 제작에 사용했습니다. CC0
- [Kenney Pattern Pack](https://kenney.nl/assets/pattern-pack), [Particle Pack](https://kenney.nl/assets/particle-pack), [Interface Sounds](https://kenney.nl/assets/interface-sounds)를 패턴, 콤보 연출과 확인음에 사용했습니다. CC0
- 한글은 [Noto Sans KR](https://fonts.google.com/noto/specimen/Noto+Sans+KR)로 제작한 글리프를 사용합니다.

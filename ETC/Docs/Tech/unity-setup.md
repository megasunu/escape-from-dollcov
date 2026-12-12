# 유니티 프로젝트 생성 안내

유니티 프로젝트는 저장소의 `GAME` 폴더다. 문서와 도구는 `ETC` 폴더에 둔다.
(아래 1~5는 처음 프로젝트를 만들 때의 기록이다. 지금은 `GAME` 폴더를 허브에서 열기만 하면 된다.)

## 1. 준비
1. 대용량 파일 관리 도구 설치 후 한 번 실행: `git lfs install`
2. 유니티 허브에서 **유니티 6 장기 지원판** 최신 판 설치
   - 함께 설치할 모듈: 윈도우 빌드 지원 (필요하면 리눅스 빌드 지원)

## 2. 프로젝트 만들기
1. 유니티 허브 → 새 프로젝트 → **범용 3차원 (URP)** 견본 선택
2. 위치는 임시 폴더로 하고 이름은 `escape-from-dollcov`로 만든다.
3. 편집기를 한 번 열었다 닫는다.
4. 만들어진 폴더 안의 `Assets`, `Packages`, `ProjectSettings` 세 폴더를
   이 저장소의 `GAME` 폴더로 옮긴다. (`Library`, `Temp` 등은 옮기지 않는다)
5. 유니티 허브에서 "디스크에서 추가"로 `GAME` 폴더를 연다.

## 3. 편집기 설정 확인
- 프로젝트 설정 → 편집기
  - 버전 관리 방식: 보이는 메타 파일
  - 자산 직렬화 방식: 항상 텍스트
- 프로젝트 설정 → 플레이어 → 입력 처리: 새 입력 체계로 설정

## 4. 꾸러미 설치 (꾸러미 관리자)
- 입력 체계 (Input System)
- 시네머신 (Cinemachine)
- 텍스트메시 프로 (기본 포함)
- 다중 접속 관련 꾸러미는 4단계에서 설치

## 5. 첫 제출
`Assets`, `Packages`, `ProjectSettings`를 제출하고 올린다.
`Library` 폴더가 제출 목록에 보이면 무시 목록 설정을 확인한다.

## 폴더 구조 약속
```
GAME/Assets/
  Data/              게임 수치와 목록 (코드 파일). 어셈블리 Dollcov.Data
    Items/ Loot/ Maps/ Enemies/ Quests/ Hideout/ Traders/ Appearance/
    BaseContent.cs   기본 자료 전체를 등록하는 곳
  Systems/           동작하는 코드. 어셈블리 Dollcov.Game (아래 Rules, Editor 제외)
    Rules/           엔진 없는 규칙과 등록부, 모드 적용기. 어셈블리 Dollcov.Core (규칙 자동 검사 대상)
    Flow/            시작, 설정, 저장, 오류 창
    Actors/          캐릭터, 적 판단, 총, 투척물
    World/           지도 생성, 상자, 탈출구, 덫, 보급품
    Camera/  UI/  Common/
    Modding/         모드 폴더 읽기
    Editor/          편집기 전용. 어셈블리 Dollcov.Editor
    Scenes/          실행용 빈 장면 (편집기가 자동으로 만든다)
  Art/               그림·소리 자료
  ThirdParty/        외부에서 가져온 자산 (생기면)
```

### 자료와 코드를 나누는 원칙
- **Data** 에는 "무엇이 있는가"(이름, 수치, 목록)만 둔다. 규칙이나 계산은 넣지 않는다.
- **Systems/Rules** 의 등록부(`ItemDatabase`, `MapDatabase` 등)는 비어 있는 상태로 시작하고,
  게임 시작 때 `ModLoader.LoadAll()` 이 기본 자료 → 모드 순서로 채운다.
- 같은 이름표로 다시 등록하면 덮어쓴다. 그래서 모드가 기본 자료를 바꾸거나 새 항목을 더할 수 있다.
- 새 행동 방식(새 적 종류, 새 시설 효과 등)은 코드가 필요하다. 수치와 이름은 자료만으로 바꿀 수 있다.

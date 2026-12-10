# 저장소에서 게임 빌드하고 실행하기

내 컴퓨터에 유니티를 깔지 않아도, 깃허브가 대신 게임을 만들어 줍니다.

- **브라우저판**: 깃허브 페이지에 올라갑니다. 주소만 열면 바로 해 볼 수 있습니다.
  `https://megasunu.github.io/escape-from-dollcov/`
- **윈도우판**: 압축 파일로 받아서 풀고 실행합니다 (유니티 필요 없음).
- **코드 검사**: 올릴 때마다 컴파일과 규칙 자동 검사가 돌아갑니다.

유니티 빌드에는 유니티 계정의 사용 허가가 필요합니다. 그래서 처음 한 번은 아래처럼 설정해야 합니다.

## 1. 유니티 사용 허가 파일 꺼내기 (처음 한 번)
1. 유니티 허브 → 왼쪽 아래 톱니바퀴(설정) → **Licenses** → 무료 개인 사용 허가(Personal)가 있는지 확인합니다.
   없으면 **Add → Get a free personal license** 를 누릅니다.
2. 아래 파일을 메모장으로 엽니다.
   - 윈도우: `C:\ProgramData\Unity\Unity_lic.ulf`
     (`ProgramData` 는 숨김 폴더입니다. 탐색기 주소창에 위 경로를 그대로 붙여 넣으면 열립니다)
   - 맥: `/Library/Application Support/Unity/Unity_lic.ulf`
3. 내용을 **전부** 복사합니다 (`<?xml` 로 시작해서 `</root>` 로 끝납니다).

## 2. 저장소에 비밀값 넣기 (처음 한 번)
1. 깃허브 저장소 화면 → **Settings** → 왼쪽 **Secrets and variables → Actions** → **New repository secret**.
2. 세 개를 만듭니다.

| 이름 | 값 |
|---|---|
| `UNITY_LICENSE` | 1단계에서 복사한 파일 내용 전체 |
| `UNITY_EMAIL` | 유니티 계정 이메일 |
| `UNITY_PASSWORD` | 유니티 계정 비밀번호 |

비밀값은 저장한 뒤에는 아무도(저장소 주인도) 볼 수 없고, 빌드할 때만 쓰입니다.
유니티 계정에 2단계 인증을 켜 두셨다면 빌드에서 로그인이 막힐 수 있습니다. 그때는 알려 주세요.

## 3. 깃허브 페이지 켜기 (처음 한 번, 첫 빌드가 끝난 뒤)
1. 첫 빌드가 끝나면 저장소에 `gh-pages` 갈래가 생깁니다.
2. **Settings → Pages** → **Source: Deploy from a branch** → 갈래 `gh-pages`, 폴더 `/ (root)` → **Save**.
3. 몇 분 뒤 `https://megasunu.github.io/escape-from-dollcov/` 에서 열립니다.

## 4. 빌드 돌리기
- 게임 코드가 바뀌어 저장소에 올라가면 자동으로 빌드됩니다.
- 직접 다시 돌리려면 **Actions** 탭 → 왼쪽 **게임 빌드** → 가장 위 실행 → 오른쪽 위 **Re-run all jobs**.
- 처음 빌드는 30~60분쯤 걸립니다. 그다음부터는 준비 파일을 재사용해서 더 빨라집니다.
- 윈도우판 받기: **Actions** → 끝난 실행을 누름 → 아래 **Artifacts** 의 `Dollcov-StandaloneWindows64` → 풀고 `EscapeFromDollcov.exe` 실행.
- 빌드가 실패하면 그 실행 화면의 빨간 단계를 눌러 나온 내용을 복사해 보내 주세요.

## 브라우저판에서 다른 점
- 저장은 브라우저 저장소에 됩니다. 같은 브라우저로 다시 열면 이어서 할 수 있습니다.
- 모드는 쓸 수 없습니다 (브라우저는 내 컴퓨터 폴더를 읽을 수 없음).
- 컴퓨터용보다 느릴 수 있습니다. 크롬이나 엣지를 권합니다. 화면 오른쪽 아래 단추로 전체 화면이 됩니다.
- 오류가 나면 F9 로 복사합니다. 브라우저가 복사를 막으면 F12 → Console 에도 같은 내용이 찍힙니다.
- 휴대전화는 지원하지 않습니다 (키보드·마우스 조작).

## 개발자용
- 빌드 입구: `GAME/Assets/Systems/Editor/CiBuild.cs` (장면을 만든 뒤 빌드)
- 설정 파일: `.github/workflows/build.yml` (유니티 빌드 도구 game-ci 사용), `.github/workflows/check.yml`
- 브라우저 전용 처리: `GAME/Assets/Systems/Web` (저장 동기화, 클립보드)

# escape-from-dollcov

3차원 미소녀 탈출형 사격 게임. 유니티 · 개인용 컴퓨터 · 최대 4인 온라인 협동 · 스팀 출시 목표.

## 바로 해 보기
- **브라우저에서**: https://megasunu.github.io/escape-from-dollcov/ (저장소가 자동으로 빌드해 올립니다 · [설정 방법](ETC/Docs/Tech/online-build.md))
- **유니티 편집기에서**: [게임 실행 방법](ETC/Docs/Design/how-to-play.md) 을 따라 하세요. 유니티 허브만 설치하면 됩니다.

## 저장소 구조
```
GAME/                 유니티 프로젝트 (유니티 허브에서 이 폴더를 엽니다)
  Assets/
    Data/             게임 수치와 목록: 물건, 상자, 지도, 적, 임무, 은신처, 상인, 외형 색
    Systems/          동작하는 코드
      Rules/          엔진 없는 규칙 (가방, 체력, 탄약, 진행, 등록부, 모드 적용)
      Flow/ Actors/ World/ Camera/ UI/ Common/
      Modding/        모드 불러오기
      Web/            브라우저판 전용 처리
      Editor/         편집기 전용
    Art/              셰이더, 글꼴, 몸·뼈 자료 (지형·소품·질감·소리는 코드로 만든다)
  Packages/  ProjectSettings/
ETC/
  Docs/               기획(Design) · 계획(Plan) · 기술(Tech) 문서
  Tools/              코드 검사, 효과음 검사, 메타 파일 생성, 규칙 자동 검사, 브라우저판 화면 찍기
.github/workflows/    저장소 자동 실행: 코드 검사, 게임 빌드(브라우저판·윈도우판)
```

## 문서
- [개발 계획안](ETC/Docs/Plan/development-plan.md)
- [게임 실행 방법과 조작법](ETC/Docs/Design/how-to-play.md)
- [게임 기획 기본 문서](ETC/Docs/Design/game-design.md)
- [인간형 캐릭터 육체 분할 계획](ETC/Docs/Design/character-parts.md)
- [의상·장신구 계획 (초안)](ETC/Docs/Design/costume-parts.md)
- [은신처 체계 설계 (동료 인형 포함)](ETC/Docs/Design/safehouse/01_시스템_개요.md)
- [모드 만드는 법](ETC/Docs/Tech/modding.md)
- [저장소에서 빌드하고 실행하기](ETC/Docs/Tech/online-build.md)
- [기술 선택 기록](ETC/Docs/Tech/tech-decisions.md)
- [유니티 프로젝트 안내](ETC/Docs/Tech/unity-setup.md)
- [작업 규칙](ETC/Docs/Plan/workflow.md)
- [전반 품질 높이기 작업 목록과 결과](ETC/Docs/Plan/quality-pass.md)
- [개발용 도구 사용법](ETC/Docs/Tech/dev-tools.md)
- [외부 자산 출처 기록](ETC/Docs/Tech/asset-credits.md)

## 개발자용
- 코드 검사(컴파일 + 규칙 검사 + 효과음 검사): `UNITY_DATA=<유니티 편집기 Data 폴더> bash ETC/Tools/compile_check.sh`
- 효과음만 검사하거나 WAV 로 내보내기: `UNITY_DATA=<Data 폴더> bash ETC/Tools/sfx_check.sh [폴더]`
- `.meta` 파일 생성: `python3 ETC/Tools/gen_meta.py`
- 브라우저판 화면 찍기: `node ETC/Tools/web_screenshot.js <저장 폴더> [순서]`
- 자세한 쓰는 법: [개발용 도구 사용법](ETC/Docs/Tech/dev-tools.md)

## 처음 받는 경우
```
git lfs install
git clone https://github.com/megasunu/escape-from-dollcov
```

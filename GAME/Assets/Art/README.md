# Art — 그림·소리 자료

지형·건물·소품·총·효과·질감 무늬·소리는 모두 코드가 만듭니다 (`Systems/World/Surfaces.cs`, `RaidProps.cs`, `Common/Fx.cs`, `Common/SfxSynth*.cs` 등).
지금 여기 있는 것은 셰이더(`Shaders/Resources`: 겉면 무늬·효과·빛무리·얼굴·만화풍), 글꼴(`Fonts`), 몸·뼈 자료(`Body`, `Bones`)뿐입니다.
셰이더를 더하면 `Systems/Editor/ProjectSetup.cs` 의 `RuntimeShaders`(빌드 항상 포함 목록)에도 등록해야 브라우저판에서 빠지지 않습니다. 자료가 더 생기면 아래처럼 나눠 넣습니다.

```
Art/
  Models/     캐릭터·무기·소품 모형
  Textures/   그림 (아이콘 제외)
  Materials/  재질
  Shaders/    표면 그리기 방식
  Icons/      물건 아이콘
  Sounds/     효과음
  Music/      배경 음악
  Fonts/      글꼴
```

모드 대비 약속:
- 파일 이름을 바꾸지 않습니다. 모드는 `Mods/<모드>/art/` 아래에 같은 경로·이름의 파일을 넣어 바꿔 끼웁니다
  (`ModLoader.FindArt`, 자세한 내용은 `ETC/Docs/Tech/modding.md`).
- 외부에서 가져온 자료는 `ETC/Docs/Tech/asset-credits.md` 에 출처를 적습니다.

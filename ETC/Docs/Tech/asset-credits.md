# 외부 자산 출처 기록

| 자산 이름 | 종류 | 출처 | 사용 조건 | 저장소 포함 여부 |
|---|---|---|---|---|
| 나눔고딕 (NanumGothic Regular) | 글꼴 | 네이버, 구글 글꼴 저장소 google/fonts | SIL 오픈 글꼴 사용 허가 1.1 (상업 이용 가능, 글꼴만 따로 팔기 금지) — `GAME/Assets/Art/Fonts/NanumGothic-OFL.txt` | 포함 (`GAME/Assets/Art/Fonts/Resources/NanumGothic.ttf`) |
| BodyParts3D 4.0 (뼈 199개, partof_BP3D_4.0_obj_99) | 3차원 모형 (사람 뼈) | The Database Center for Life Science, https://dbarchive.biosciencedbc.jp/en/bodyparts3d/ | 크리에이티브 커먼즈 저작자표시 4.0 국제 (상업 이용·수정·재배포 가능, 출처 표시 필요). 표시 문구: "BodyParts3D, © The Database Center for Life Science licensed under CC Attribution 4.0 International". 게임 안 뼈대 보기 화면에도 출처를 적음. 크기·위치를 게임 기준으로 바꾸고 삼각형 수를 줄여 씀 (`ETC/Tools/bone_import.py`) | 포함 (`GAME/Assets/Art/Bones/Resources/HumanBones.bytes`, 계산한 위치 `GAME/Assets/Systems/Rules/Anatomy/HumanSkeletonPose.cs`) |

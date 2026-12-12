# 몸 확인용 그림 도구

몸 자료(`HumanBody.bytes`)나 `body_import.py` 가 남기는 덤프를 numpy 깊이 버퍼로 그려 보는 개발용 스크립트들.
모두 이 폴더를 현재 폴더로 두고 실행한다 (`cd ETC/Tools/bodyview`).

- `zr.py`: 삼각형 깊이 버퍼 그리기 (`zrender(층들, 파일, 'front'|'side'|'back', box, px)`).
- `views.py <out.png>`: 3면도와 발 확대 (`HumanBody.bytes` 를 읽는다).
- `hipview.py`, `torsoview.py`, `footview.py <out.png>`: 골반·몸통·발 확대.
- `BODY_DUMP=dump.pkl` 로 `body_import.py` 를 돌리면 마지막 몸을 덤프한다. 이를 읽는 것:
  `flipmap.py dump.pkl` (법선과 거꾸로 된 면 분포), `openchk.py dump.pkl` (묶은 뒤 열린 모서리 높이별),
  `chestdbg.py <out> dump.pkl` (거꾸로 된 면을 빨갛게), `backview.py`, `neckview.py`, `seamchk.py`.
- `STAGE_DUMP=<폴더>` 를 주면 단계별 덤프(`0_fit`, `1_infl`, `2_refine`, `3_mh`, `a_fill` … `g_unt`)를 남긴다.
  `stagev.py <out> a_fill g_unt …` (사타구니 단계별), `gz.py <out> <단계>`, `xs.py <out> <단계…>` (가슴 골 단면). 단계 덤프는 `../stages/` 에서 찾는다.
- `waist.py`, `hipw.py`: 허리·엉덩이 폭 재기. `hairsheet.py`, `hairview.py`: 머리 모양 확인.
- `hairsheet.py`: 뒷머리 18가지 한눈 그림 (견본에서 옮긴 것은 그 견본의 앞머리·옆머리와 함께).
- 게임 화면 피부 확대: `SCALE=2 node ETC/Tools/web_screenshot.js <폴더> skin` (피부 층 전신·골반·발·옆·머리를 두 배 해상도로).

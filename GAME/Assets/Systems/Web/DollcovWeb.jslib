// 브라우저판 전용 도우미. 유니티가 브라우저용으로 만들 때만 쓰인다.
mergeInto(LibraryManager.library, {
  // 저장 파일을 브라우저 저장소에 바로 기록한다 (탭을 닫아도 남도록).
  DollcovSyncFiles: function () {
    if (typeof FS !== 'undefined' && FS.syncfs) {
      FS.syncfs(false, function (err) { if (err) console.warn('[돌코프] 저장 동기화 실패', err); });
    }
  },
  // 글을 컴퓨터 클립보드에 복사한다 (오류 내용 복사용).
  DollcovCopyText: function (ptr) {
    var text = UTF8ToString(ptr);
    console.log(text);
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).catch(function (e) { console.warn('[돌코프] 복사 실패', e); });
    }
  }
});

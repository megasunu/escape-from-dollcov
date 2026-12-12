using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Dollcov.Game
{
    /// <summary>브라우저판에서만 필요한 일 (저장 동기화, 클립보드). 그 밖의 환경에서는 일반 방식으로 처리한다.</summary>
    public static class WebBridge
    {
        public static bool IsBrowser => Application.platform == RuntimePlatform.WebGLPlayer;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DollcovSyncFiles();
        [DllImport("__Internal")] static extern void DollcovCopyText(string text);
#endif

        /// <summary>파일을 쓴 뒤 부른다. 브라우저판에서는 브라우저 저장소에 바로 기록한다.</summary>
        public static void SyncFiles()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            DollcovSyncFiles();
#endif
        }

        public static void CopyText(string text)
        {
            GUIUtility.systemCopyBuffer = text;
#if UNITY_WEBGL && !UNITY_EDITOR
            DollcovCopyText(text);
#endif
        }
    }
}

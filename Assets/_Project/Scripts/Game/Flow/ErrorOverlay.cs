using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 게임 도중 생긴 오류를 화면 위쪽에 작게 보여 준다. F9로 오류 내용을 복사해 개발자에게 보낼 수 있다.
    /// 같은 내용은 저장 폴더의 error_log.txt에도 남는다.
    /// </summary>
    public class ErrorOverlay : MonoBehaviour
    {
        struct Entry
        {
            public string Message;
            public string Stack;
            public int Count;
        }

        readonly List<Entry> m_Entries = new List<Entry>();
        bool m_Hidden;
        string m_LogPath;
        float m_CopiedAt = -10f;

        void OnEnable()
        {
            m_LogPath = Path.Combine(Application.persistentDataPath, "error_log.txt");
            Application.logMessageReceived += OnLog;
        }

        void OnDisable() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            for (int i = 0; i < m_Entries.Count; i++)
            {
                if (m_Entries[i].Message != message) continue;
                var e = m_Entries[i];
                e.Count++;
                m_Entries[i] = e;
                return;
            }
            if (m_Entries.Count >= 8) m_Entries.RemoveAt(0);
            m_Entries.Add(new Entry { Message = message, Stack = stack, Count = 1 });
            m_Hidden = false;
            try
            {
                File.AppendAllText(m_LogPath, $"[{System.DateTime.Now:yyyy-MM-dd HH:mm:ss}] {type}: {message}\n{stack}\n");
            }
            catch
            {
                // 기록 실패는 무시 (오류 기록 중 오류로 무한 반복 방지)
            }
        }

        string AllText()
        {
            var sb = new StringBuilder();
            sb.Append("돌코프 오류 보고 · 유니티 ").Append(Application.unityVersion).Append(" · ").Append(SystemInfo.operatingSystem).Append('\n');
            foreach (var e in m_Entries)
                sb.Append(e.Message).Append(e.Count > 1 ? $" (×{e.Count})" : "").Append('\n').Append(e.Stack).Append('\n');
            return sb.ToString();
        }

        void Update()
        {
            if (m_Entries.Count == 0) return;
            if (Input.GetKeyDown(KeyCode.F9))
            {
                GUIUtility.systemCopyBuffer = AllText();
                m_CopiedAt = Time.unscaledTime;
            }
            if (Input.GetKeyDown(KeyCode.F10)) m_Hidden = !m_Hidden;
        }

        void OnGUI()
        {
            if (m_Entries.Count == 0 || m_Hidden) return;
            GUI.depth = -1000;
            var last = m_Entries[m_Entries.Count - 1];
            float w = Mathf.Min(Screen.width - 20, 900);
            var r = new Rect((Screen.width - w) / 2f, 6, w, 64);
            var old = GUI.color;
            GUI.color = new Color(0.35f, 0.05f, 0.05f, 0.92f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string first = last.Message.Length > 140 ? last.Message.Substring(0, 140) + "…" : last.Message;
            string help = Time.unscaledTime - m_CopiedAt < 3f
                ? "복사했습니다! 메시지 창에 붙여 넣어 보내 주세요."
                : $"오류 {m_Entries.Count}건 — F9: 내용 복사 · F10: 숨기기";
            GUI.Label(new Rect(r.x + 10, r.y + 6, r.width - 20, 26), first);
            GUI.Label(new Rect(r.x + 10, r.y + 34, r.width - 20, 26), help);
            GUI.color = old;
        }
    }
}

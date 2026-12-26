using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 소품 자리 판정의 기록. 자리를 정할 때 쓰는 물리 엔진의 겹침 검사는 기계(편집기와 브라우저)마다 맞닿은 자리에서 답이 갈리는데,
    /// 한 번만 갈려도 뒤따르는 난수가 모두 밀려 지형이 통째로 달라지고 미리 지은 길을 못 쓰게 된다.
    /// 그래서 빌드할 때의 답을 차례대로 적어 두고 게임에서는 그대로 읽는다. 한 바이트에 자리 표(7비트)와 답(1비트)을 담는다.
    /// 자리 표가 어긋나면 설계가 달라진 것이므로 그때부터는 읽지 않고 직접 검사한다.
    /// </summary>
    public sealed class SpotTape
    {
        readonly byte[] m_Read;
        readonly List<byte> m_Log;
        int m_At;
        bool m_Lost;

        /// <summary>적어 둔 것이 없으면(null) 직접 검사하면서 적는다.</summary>
        public SpotTape(byte[] read) { m_Read = read; if (read == null) m_Log = new List<byte>(); }

        public byte[] Written => m_Log?.ToArray();
        public string State => m_Read == null ? "자리 기록 없음" : m_Lost ? $"자리 기록 {m_At}/{m_Read.Length} 에서 어긋남" : $"자리 기록 {m_At}/{m_Read.Length}";

        /// <summary>0.5m 칸으로 접은 자리 표 (0~127).</summary>
        static int Tag(Vector3 p) => (int)Math.Floor((p.x + p.z * 1.7 + 4000.0) * 2.0) & 127;

        public bool Next(Vector3 p, Func<bool> check)
        {
            int tag = Tag(p);
            if (m_Read != null && !m_Lost && m_At < m_Read.Length)
            {
                byte b = m_Read[m_At];
                // 칸 경계에서는 끝자리 차이로 옆 칸이 될 수 있다
                int off = (tag - (b >> 1)) & 127;
                if (off <= 1 || off == 127) { m_At++; return (b & 1) == 1; }
                m_Lost = true;
            }
            bool ok = check();
            m_Log?.Add((byte)(tag << 1 | (ok ? 1 : 0)));
            return ok;
        }
    }
}

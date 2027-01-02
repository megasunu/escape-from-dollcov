using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>걷는 은신처의 화면에 뜨는 글의 갈래.</summary>
    public enum TagKind
    {
        /// <summary>시설·방·계단의 이름</summary>
        Place,
        /// <summary>동료의 이름</summary>
        Name,
        /// <summary>말풍선</summary>
        Bubble,
    }

    /// <summary>놓을 글 하나. 자리는 화면 좌표(왼쪽 위가 0, 아래로 늘어남)이고 X 는 가운데, Y 는 윗변이다.</summary>
    public struct TagItem
    {
        public TagKind Kind;
        public float X, Y, W, H;
        /// <summary>주인공까지의 거리 (m)와 이름이 보이기 시작하는 거리.</summary>
        public float Distance, Range;
        /// <summary>말을 걸 수 있는 동료의 이름: 언제나 또렷하게 보인다.</summary>
        public bool Must;
        /// <summary>방금까지 보이던 것. 거리가 엇비슷할 때 둘이 번갈아 깜박이지 않게 조금 앞세운다.</summary>
        public bool Shown;

        /// <summary>정해진 위로 올린 길이와 짙기 (0 이면 숨김).</summary>
        public float Lift, Alpha;
        public float Top => Y - Lift;
    }

    /// <summary>
    /// 이름표와 말풍선이 겹치지 않게 놓는 셈. 말을 걸 수 있는 동료의 이름, 가까운 말풍선 셋, 나머지 이름의 차례로 자리를 잡고,
    /// 먼저 놓인 것과 겹치면 조금 올려 보고, 그래도 걸치면 옅게 하거나 숨긴다.
    /// </summary>
    public static class TagLayout
    {
        /// <summary>한 번에 보이는 말풍선의 수.</summary>
        public const int MostBubbles = 3;
        /// <summary>겹친 이름을 올려 보는 가장 큰 높이, 글 사이의 틈.</summary>
        public const float MostLift = 34f, Gap = 2f;
        /// <summary>작은 쪽 넓이의 이만큼까지 걸치면 옅게 남기고, 넘으면 숨긴다.</summary>
        public const float Graze = 0.12f;
        /// <summary>걸친 깊이(가로와 세로 가운데 짧은 쪽)가 글 높이의 이만큼을 넘어도 숨긴다.</summary>
        public const float Bite = 0.2f;
        public const float Faint = 0.35f;
        const float Keep = 0.6f;

        // 화면을 그릴 때마다 부르므로 그릇을 새로 만들지 않는다 (화면은 한 줄기에서만 그린다)
        static readonly List<int> s_Order = new List<int>();
        static readonly List<TagItem> s_Put = new List<TagItem>();

        static float Near(in TagItem t) => t.Distance - (t.Shown ? Keep : 0f);
        static int Rank(in TagItem t) => t.Must ? 0 : t.Kind == TagKind.Bubble ? 1 : 2;
        static bool Before(in TagItem a, in TagItem b) { int p = Rank(a), q = Rank(b); return p != q ? p < q : Near(a) < Near(b); }

        /// <summary>items 의 Lift 와 Alpha 를 채운다.</summary>
        public static void Place(List<TagItem> items)
        {
            var order = s_Order; var put = s_Put;
            order.Clear(); put.Clear();
            // 글은 많아야 서른 남짓이라 끼워 넣으며 차례를 잡는다. 같으면 먼저 온 것이 앞선다
            for (int i = 0; i < items.Count; i++)
            {
                int at = i;
                while (at > 0 && Before(items[i], items[order[at - 1]])) at--;
                order.Insert(at, i);
            }
            int bubbles = 0;
            foreach (int i in order)
            {
                var t = items[i];
                t.Lift = 0f; t.Alpha = 1f;
                bool bubble = t.Kind == TagKind.Bubble;
                if (bubble && ++bubbles > MostBubbles) { t.Alpha = 0f; items[i] = t; continue; }
                float free = Raise(t, put);
                if (t.Must || bubble)
                {
                    // 꼭 보여야 하는 것은 빌 때까지 올린다. 화면 위로 나가면 아래로 내린다
                    t.Lift = free;
                    if (t.Top < 0f) t.Lift = -Drop(t, put);
                }
                else if (free <= MostLift) t.Lift = free;
                else
                {
                    float worst = 0f, bite = 0f;
                    foreach (var q in put) { worst = Math.Max(worst, Cover(t, q)); bite = Math.Max(bite, Depth(t, q)); }
                    t.Alpha = worst <= Graze && bite <= Bite ? Faint : 0f;
                }
                if (t.Alpha > 0f && !t.Must && !bubble) t.Alpha *= Edge(t);
                items[i] = t;
                if (t.Alpha > 0f) put.Add(t);
            }
        }

        /// <summary>보이는 거리의 끝에서는 스러지듯 옅어진다.</summary>
        static float Edge(TagItem t) => t.Range <= 0f ? 1f : Math.Max(0.15f, Math.Min(1f, (t.Range - t.Distance) / (t.Range * 0.25f)));

        static bool Hit(TagItem a, TagItem b) => Math.Abs(a.X - b.X) < (a.W + b.W) * 0.5f && a.Top < b.Top + b.H && b.Top < a.Top + a.H;

        /// <summary>겹친 넓이가 작은 쪽 넓이에서 차지하는 몫.</summary>
        public static float Cover(TagItem a, TagItem b)
        {
            float w = Math.Min(a.X + a.W * 0.5f, b.X + b.W * 0.5f) - Math.Max(a.X - a.W * 0.5f, b.X - b.W * 0.5f), h = Math.Min(a.Top + a.H, b.Top + b.H) - Math.Max(a.Top, b.Top);
            return w <= 0f || h <= 0f ? 0f : w * h / Math.Max(1f, Math.Min(a.W * a.H, b.W * b.H));
        }

        /// <summary>걸친 깊이가 낮은 쪽 글 높이에서 차지하는 몫.</summary>
        public static float Depth(TagItem a, TagItem b)
        {
            float w = Math.Min(a.X + a.W * 0.5f, b.X + b.W * 0.5f) - Math.Max(a.X - a.W * 0.5f, b.X - b.W * 0.5f), h = Math.Min(a.Top + a.H, b.Top + b.H) - Math.Max(a.Top, b.Top);
            return Math.Max(0f, Math.Min(w, h)) / Math.Max(1f, Math.Min(a.H, b.H));
        }

        /// <summary>아무것과도 겹치지 않을 때까지 올린 높이. 늘 위로만 가므로 끝난다.</summary>
        static float Raise(TagItem t, List<TagItem> put)
        {
            for (int i = 0; i < put.Count; i++)
                if (Hit(t, put[i])) { t.Lift = t.Y - (put[i].Top - t.H - Gap); i = -1; }
            return t.Lift;
        }

        static float Drop(TagItem t, List<TagItem> put)
        {
            t.Lift = Math.Min(0f, t.Y);
            for (int i = 0; i < put.Count; i++)
                if (Hit(t, put[i])) { t.Lift = t.Y - (put[i].Top + put[i].H + Gap); i = -1; }
            return -t.Lift;
        }
    }
}

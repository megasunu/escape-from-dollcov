using System;

namespace Dollcov.Core.Progress
{
    /// <summary>가구의 겉면. 게임에서는 같은 이름의 질감(Surf)으로 칠한다.</summary>
    public enum Stuff { Plaster, Wood, Metal, Concrete, Leaf }

    /// <summary>
    /// 가구 모양을 받아 그리는 곳. 게임에서는 그물에 담고, 검사에서는 면 수와 윗면의 높이를 잰다.
    /// 좌표는 물건 기준이다: 앞이 -z, 바닥이 y = 0. 돌림은 유니티의 오일러 각(도)과 같은 차례다.
    /// </summary>
    public interface IFurniturePen
    {
        /// <summary>상자 (면 12).</summary>
        void Box(float x, float y, float z, float w, float h, float d, Tint c, Stuff s, float rx, float ry, float rz, float tex);
        /// <summary>원기둥: 길이 h, 반지름 r0(아래)·r1(위). 아랫면은 bottom 일 때만.</summary>
        void Cyl(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, Stuff s, float rx, float ry, float rz, Tint? top, bool bottom);
        /// <summary>찌그러진 공 (면 42).</summary>
        void Ball(float x, float y, float z, float w, float h, float d, Tint c, Stuff s);
        /// <summary>모서리를 둥글린 상자 (면 38). puff 면 방석처럼 부풀어 보이게 그늘을 잇고, 아니면 윗면이 평평하다.</summary>
        void Soft(float x, float y, float z, float w, float h, float d, float bevel, bool puff, Tint c, Stuff s, float rx, float ry, float rz, float tex);
        /// <summary>점 (nx + 1) × (nz + 1) 개를 잇는 천 (x 가 먼저 늘고, 위쪽이 겉). both 면 뒷면도 그린다.</summary>
        void Sheet(float[] xyz, int nx, int nz, Tint c, Stuff s, bool both);
        /// <summary>잎 하나 (앞뒤 세모 둘).</summary>
        void Blade(float x0, float y0, float z0, float x1, float y1, float z1, float sx, float sz, Tint root, Tint tip);
    }

    /// <summary>모서리를 둥글린 상자의 점과 면. 게임과 검사가 같은 모양을 쓰도록 한곳에서 만든다.</summary>
    public static class SoftBox
    {
        /// <summary>고리 셋(밑, 어깨, 윗면) × 여덟 점.</summary>
        public const int Points = 24, Faces = 38;
        /// <summary>면의 꼭짓점 번호. 마지막 여섯 면이 윗면이다.</summary>
        public static readonly int[] Index = MakeIndex();
        public const int CapStart = 32 * 3;

        static int[] MakeIndex()
        {
            var l = new int[Faces * 3];
            int n = 0;
            void F(int a, int b, int c) { l[n++] = a; l[n++] = b; l[n++] = c; }
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 8; i++)
                {
                    int a = ring * 8 + i, b = ring * 8 + (i + 1) % 8;
                    F(a, a + 8, b); F(a + 8, b + 8, b);
                }
            for (int i = 1; i < 7; i++) F(16, 16 + i + 1, 16 + i);
            return l;
        }

        /// <summary>점(pts)과 법선(nrm)을 세 수씩 적는다. 가운데가 원점이다.</summary>
        public static void Fill(float w, float h, float d, float bevel, float[] pts, float[] nrm)
        {
            float b = Math.Min(bevel, Math.Min(h * 0.9f, Math.Min(w, d) * 0.3f));
            for (int ring = 0; ring < 3; ring++)
            {
                float inset = ring == 2 ? b : 0f, x = w * 0.5f - inset, z = d * 0.5f - inset, k = b, y = ring == 0 ? -h * 0.5f : ring == 1 ? h * 0.5f - b : h * 0.5f;
                float up = ring == 0 ? 0f : ring == 1 ? 0.45f : 2.6f;
                for (int i = 0; i < 8; i++)
                {
                    // 오른쪽 면의 두 점부터 x → z 방향으로 돈다
                    int side = i / 2;
                    bool second = i % 2 == 1;
                    float sx = side == 0 ? 1f : side == 2 ? -1f : second == (side == 1) ? -1f : 1f;
                    float sz = side == 1 ? 1f : side == 3 ? -1f : second == (side == 0) ? 1f : -1f;
                    bool onX = side % 2 == 0;
                    int at = (ring * 8 + i) * 3;
                    pts[at] = sx * (onX ? x : x - k); pts[at + 1] = y; pts[at + 2] = sz * (onX ? z - k : z);
                    float nx = sx * (onX ? 1f : 0.3f), nz = sz * (onX ? 0.3f : 1f), len = (float)Math.Sqrt(nx * nx + nz * nz + up * up);
                    nrm[at] = nx / len; nrm[at + 1] = up / len; nrm[at + 2] = nz / len;
                }
            }
        }
    }

    /// <summary>가구 하나의 모습: 짜임(0~2), 빛깔(0~3), 낡거나 부서졌는지, 자잘한 짜임의 씨앗.</summary>
    public readonly struct FurnitureLook
    {
        public readonly int Form, Tone, Seed;
        public readonly bool Worn;
        public FurnitureLook(int form, int tone, bool worn, int seed) { Form = form; Tone = tone; Worn = worn; Seed = seed; }

        /// <summary>키 큰 가구는 그물을 나눠 쓰므로 씨앗을 몇 가지로 묶는다.</summary>
        public const int Sharing = 2;
        public int Key => (Form * 4 + Tone) * 2 * Sharing + (Worn ? Sharing : 0) + Seed % Sharing;
        /// <summary>나눠 쓰는 그물의 모습 (씨앗까지 열쇠로 정해진다).</summary>
        public FurnitureLook Shared() => new FurnitureLook(Form, Tone, Worn, Key * Sharing * 7 + Seed % Sharing);

        /// <summary>사람을 가리면 숨는 키 큰 가구: 물건마다 따로 숨고, 그물은 모습이 같은 것끼리 나눠 쓴다.</summary>
        public static bool Tall(PlanProp k) => k == PlanProp.Fridge || k == PlanProp.Wardrobe || k == PlanProp.Bookshelf || k == PlanProp.Locker || k == PlanProp.Screen || k == PlanProp.DollRack
            || k == PlanProp.Press || k == PlanProp.Capsule || k == PlanProp.ServerRack || k == PlanProp.BunkBed;

        static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h >> 1);
            }
        }

        /// <summary>
        /// 자리와 건물로 정한다: 같은 자리는 늘 같은 모습이고 지도의 난수를 쓰지 않는다.
        /// 한 건물 안에서는 빛깔을 대체로 맞추고, 교실 책상이나 병상처럼 줄지어 놓는 것은 짜임도 맞춘다.
        /// </summary>
        public static FurnitureLook Of(PlanItem i, PlanBuilding home)
        {
            int k = (int)i.Kind, own = Hash((int)Math.Round(i.X * 10f), (int)Math.Round(i.Z * 10f), k);
            int room = home != null ? Hash((int)Math.Round(home.X0 * 4f), (int)Math.Round(home.Z0 * 4f), k) : Hash((int)Math.Floor(i.X / 24f), (int)Math.Floor(i.Z / 24f), k);
            int tone = (own % 5 == 0 ? own / 5 : room) % 4, form = own / 11 % 3;
            switch (i.Kind)
            {
                case PlanProp.Locker: case PlanProp.SchoolDesk: case PlanProp.Counter: case PlanProp.Screen: case PlanProp.Shelf: form = room / 7 % 3; break;
                case PlanProp.Desk: case PlanProp.Table: case PlanProp.BunkBed: if (own % 4 != 0) form = room / 7 % 3; break;
                // 병원은 쇠 침대, 살림집은 나무 침대, 그 밖은 접는 침대나 쇠 침대
                case PlanProp.Bed: form = Clinic(home) ? 0 : home == null || Plain(home) ? (own % 3 == 0 ? 0 : 2) : 1; break;
                // 바깥과 살림집은 나무, 병원과 사무실은 방석 의자
                case PlanProp.Bench: form = Clinic(home) || home != null && (home.Look == PlanLook.Office || home.Look == PlanLook.Glass) ? 2 : room / 7 % 2; break;
                // 유리문 냉장고는 가게에
                case PlanProp.Fridge: form = home != null && home.Look == PlanLook.Shop ? (own % 3 == 0 ? 0 : 1) : own / 11 % 2 * 2; break;
            }
            return new FurnitureLook(form, tone, own / 41 % (home == null ? 3 : 6) == 0, own / 97);
        }

        static bool Clinic(PlanBuilding b) => b != null && (b.Look == PlanLook.Hospital || b.Look == PlanLook.Lab);
        static bool Plain(PlanBuilding b) => b.Look == PlanLook.Factory || b.Look == PlanLook.Metal;
    }
}

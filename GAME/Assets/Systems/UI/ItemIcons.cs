using System.Collections.Generic;
using Dollcov.Core.Icons;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 칸에 보이는 물건 그림을 만들어 두고 내준다. 무엇을 어떻게 그리는지는 규칙의 <see cref="ItemPicture"/> 에 있다 (그림 파일은 없다).
    /// 보이는 것만, 한 프레임에 정한 시간만큼만 만들고, 차례를 기다리는 물건과 그림이 없는 물건은 갈래의 흰 그림에 물건 색을 입혀 보인다.
    /// 만든 그림은 출격을 되풀이해도 그대로 쓰고, 기억이 한도를 넘으면 오래 쓰지 않은 것부터 지운다.
    /// </summary>
    public static class ItemIcons
    {
        /// <summary>한 프레임에 그림을 만드는 시간(밀리초). 넘으면 나머지는 다음 프레임에 만든다 (적어도 하나는 만든다).</summary>
        const double FrameBudget = 4.0;
        /// <summary>그림이 차지하는 기억의 한도. 기본 물건을 모두 만들어도 6MB 가 안 되고, 부착물을 여러 가지로 단 총이 나머지를 쓴다.</summary>
        const int MemoryLimit = 12 * 1024 * 1024;

        sealed class Picture { public Texture2D Tex; public int Bytes, Used; }
        sealed class GunKey { public int Version; public string Key; }

        static readonly Dictionary<string, Texture2D> s_Cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Picture> s_Pictures = new Dictionary<string, Picture>();
        static readonly Dictionary<ItemDefinition, string> s_Keys = new Dictionary<ItemDefinition, string>();
        static readonly Dictionary<ItemInstance, GunKey> s_GunKeys = new Dictionary<ItemInstance, GunKey>();
        static int s_Bytes, s_Frame = -1;
        static double s_Spent;

        /// <summary>지금까지 만든 그림의 수와 기억 크기, 만드는 데 든 시간(밀리초)과 가장 오래 걸린 하나.</summary>
        public static int Count => s_Pictures.Count;
        public static int Bytes => s_Bytes;
        public static double TotalMs { get; private set; }
        public static double WorstMs { get; private set; }

        /// <summary>물건의 그림. painted 가 거짓이면 물건 색을 입혀 그릴 흰 그림이다.</summary>
        public static Texture2D Get(ItemInstance it, out bool painted)
        {
            string key = PictureKey(it);
            painted = false;
            if (key == null) return Plain(it.Def);
            int frame = Time.frameCount;
            if (s_Pictures.TryGetValue(key, out var p) && p.Tex != null) { p.Used = frame; painted = true; return p.Tex; }
            if (s_Frame != frame) { s_Frame = frame; s_Spent = 0; }
            if (s_Spent >= FrameBudget) return Plain(it.Def);
            double from = Time.realtimeSinceStartupAsDouble;
            p = Paint(it, frame);
            double ms = (Time.realtimeSinceStartupAsDouble - from) * 1000.0;
            s_Spent += ms; TotalMs += ms;
            if (ms > WorstMs) WorstMs = ms;
            if (p == null)
            {
                // 만들지 못한 물건은 다시 만들지 않는다 (총은 열쇠를 따로 두므로 거기서도 지운다: 안 그러면 프레임마다 다시 만든다)
                if (it.Def.Weapon != null && s_GunKeys.TryGetValue(it, out var gun)) gun.Key = null;
                else s_Keys[it.Def] = null;
                return Plain(it.Def);
            }
            if (s_Pictures.TryGetValue(key, out var lost)) s_Bytes -= lost.Bytes; // 엔진이 지워 버린 것
            s_Pictures[key] = p;
            s_Bytes += p.Bytes;
            if (s_Bytes > MemoryLimit) Trim(frame);
            painted = true;
            return p.Tex;
        }

        static Picture Paint(ItemInstance it, int frame)
        {
            IconImage im = null;
            // 모드가 이상한 값을 적은 물건 하나 때문에 가방 화면이 멈추지 않게 한다
            try { im = ItemPicture.Make(it.Def, it); }
            catch (System.Exception e) { Debug.LogWarning("물건 그림을 만들지 못함: " + it.Def.Id + " " + e.Message); }
            if (im == null) return null;
            var t = new Texture2D(im.Width, im.Height, TextureFormat.RGBA32, true)
            {
                name = "물건 그림 " + it.Def.Id, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, mipMapBias = -0.35f,
            };
            t.SetPixelData(im.Pixels, 0);
            t.Apply(true, true); // 줄인 그림을 만들고 본디 기억은 놓는다
            return new Picture { Tex = t, Bytes = im.Pixels.Length * 4 / 3, Used = frame };
        }

        static string PictureKey(ItemInstance it)
        {
            if (it.Attachments != null && it.Def.Weapon != null)
            {
                if (!s_GunKeys.TryGetValue(it, out var g))
                {
                    if (s_GunKeys.Count > 512) s_GunKeys.Clear();
                    s_GunKeys[it] = g = new GunKey { Version = it.AttachVersion - 1 };
                }
                if (g.Version != it.AttachVersion) { g.Version = it.AttachVersion; g.Key = ItemPicture.KeyOf(it.Def, it); }
                return g.Key;
            }
            if (s_Keys.TryGetValue(it.Def, out var key)) return key;
            if (s_Keys.Count > 2048) s_Keys.Clear();
            return s_Keys[it.Def] = ItemPicture.KeyOf(it.Def);
        }

        /// <summary>한도의 4분의 3이 될 때까지 오래 쓰지 않은 그림을 지운다. 방금 보인 것은 지우지 않는다.</summary>
        static void Trim(int frame)
        {
            var old = new List<KeyValuePair<string, Picture>>(s_Pictures);
            old.Sort((a, b) => a.Value.Used.CompareTo(b.Value.Used));
            foreach (var o in old)
            {
                if (s_Bytes <= MemoryLimit / 4 * 3 || o.Value.Used >= frame - 2) break;
                if (o.Value.Tex != null) Object.Destroy(o.Value.Tex);
                s_Bytes -= o.Value.Bytes;
                s_Pictures.Remove(o.Key);
            }
        }

        // ── 갈래의 흰 그림 ─────────────────────────

        static Texture2D Plain(ItemDefinition def)
        {
            string key = KeyOf(def);
            if (s_Cache.TryGetValue(key, out var t) && t != null) return t;
            t = Build(key);
            s_Cache[key] = t;
            return t;
        }

        static string KeyOf(ItemDefinition def)
        {
            switch (def.Category)
            {
                case ItemCategory.Weapon:
                    if (def.Weapon != null && def.Weapon.Pellets > 1) return "shotgun";
                    return def.Width <= 2 ? "pistol" : "rifle";
                case ItemCategory.Ammo: return "ammo";
                case ItemCategory.Medical: return "medical";
                case ItemCategory.Food: return def.Medical != null && def.Medical.Hydration > 0 ? "drink" : "food";
                case ItemCategory.Armor: return "armor";
                case ItemCategory.Helmet: return "helmet";
                case ItemCategory.Boots: return "boots";
                case ItemCategory.Backpack: return "backpack";
                case ItemCategory.Valuable: return "valuable";
                case ItemCategory.Throwable: return "grenade";
                case ItemCategory.Key: return "key";
                case ItemCategory.Melee:
                    if (def.Melee == null) return "knife";
                    switch (def.Melee.Kind)
                    {
                        case MeleeKind.Blunt: return "bat";
                        case MeleeKind.Fist: return "knuckle";
                        case MeleeKind.Greatsword: return "sword";
                        default: return def.Width >= 4 ? "sword" : "knife";
                    }
                case ItemCategory.Attachment:
                    if (def.Attachment == null) return "gear";
                    switch (def.Attachment.Slot)
                    {
                        case AttachmentSlot.Optic: return "optic";
                        case AttachmentSlot.Magazine: return "mag";
                        case AttachmentSlot.Muzzle:
                        case AttachmentSlot.Barrel: return "muzzle";
                        default: return "gear";
                    }
                default: return "gear";
            }
        }

        // ── 그리기 도구 ─────────────────────────

        class Canvas
        {
            public readonly int W, H;
            public readonly float[] A;
            public Canvas(int w, int h) { W = w; H = h; A = new float[w * h]; }

            // 좌표는 0~1 (왼쪽 위가 0,0)
            public void Rect(float x0, float y0, float x1, float y1, bool erase = false)
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    if (u >= x0 && u <= x1 && v >= y0 && v <= y1) A[y * W + x] = erase ? 0f : 1f;
                }
            }

            /// <summary>타원 (가로세로 비율이 달라도 화면에서 둥글게 보이도록 픽셀 기준).</summary>
            public void Ellipse(float cx, float cy, float rx, float ry, bool erase = false)
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = ((x + 0.5f) / W - cx) / rx, v = ((y + 0.5f) / H - cy) / ry;
                    if (u * u + v * v <= 1f) A[y * W + x] = erase ? 0f : 1f;
                }
            }

            /// <summary>볼록하지 않아도 되는 다각형.</summary>
            public void Poly(bool erase, params float[] p)
            {
                int n = p.Length / 2;
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    bool inside = false;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                        if ((yi > v) != (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) inside = !inside;
                    }
                    if (inside) A[y * W + x] = erase ? 0f : 1f;
                }
            }

            /// <summary>흰 실루엣 + 어두운 테두리로 만든 그림.</summary>
            public Texture2D ToTexture()
            {
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    int ti = (H - 1 - y) * W + x; // 텍스처는 아래가 0
                    if (A[i] > 0f) { px[ti] = new Color32(255, 255, 255, 255); continue; }
                    bool edge = false;
                    for (int dy = -2; dy <= 2 && !edge; dy++)
                    for (int dx = -2; dx <= 2 && !edge; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < W && ny < H && A[ny * W + nx] > 0f) edge = true;
                    }
                    px[ti] = edge ? new Color32(0, 0, 0, 150) : new Color32(0, 0, 0, 0);
                }
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(px);
                t.Apply();
                return t;
            }
        }

        static Texture2D Build(string key)
        {
            Canvas c;
            switch (key)
            {
                case "pistol":
                    c = new Canvas(128, 80);
                    c.Rect(0.08f, 0.18f, 0.92f, 0.42f);               // 슬라이드
                    c.Poly(false, 0.5f, 0.4f, 0.82f, 0.4f, 0.76f, 0.95f, 0.5f, 0.95f); // 손잡이
                    c.Ellipse(0.42f, 0.55f, 0.1f, 0.13f);             // 방아쇠울
                    c.Ellipse(0.42f, 0.55f, 0.05f, 0.07f, true);
                    break;
                case "rifle":
                    c = new Canvas(192, 72);
                    c.Poly(false, 0.0f, 0.3f, 0.2f, 0.38f, 0.2f, 0.62f, 0.02f, 0.85f, 0.0f, 0.85f); // 개머리
                    c.Rect(0.2f, 0.28f, 0.66f, 0.6f);                 // 몸통
                    c.Rect(0.66f, 0.38f, 1.0f, 0.48f);                // 총열
                    c.Rect(0.62f, 0.34f, 0.8f, 0.56f);                // 손덮개
                    c.Poly(false, 0.44f, 0.58f, 0.53f, 0.58f, 0.58f, 0.98f, 0.48f, 0.98f); // 탄창
                    c.Poly(false, 0.28f, 0.58f, 0.35f, 0.58f, 0.33f, 0.9f, 0.26f, 0.9f);   // 손잡이
                    c.Rect(0.3f, 0.18f, 0.5f, 0.28f);                 // 위 레일
                    break;
                case "shotgun":
                    c = new Canvas(192, 64);
                    c.Poly(false, 0.0f, 0.3f, 0.22f, 0.36f, 0.22f, 0.62f, 0.02f, 0.9f, 0.0f, 0.9f);
                    c.Rect(0.22f, 0.28f, 0.5f, 0.62f);
                    c.Rect(0.5f, 0.3f, 1.0f, 0.44f);                  // 총열
                    c.Rect(0.55f, 0.48f, 0.82f, 0.64f);               // 펌프
                    c.Poly(false, 0.3f, 0.6f, 0.37f, 0.6f, 0.35f, 0.92f, 0.28f, 0.92f);
                    break;
                case "ammo":
                    c = new Canvas(80, 80);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 0.14f + i * 0.27f;
                        c.Rect(x, 0.4f, x + 0.18f, 0.92f);
                        c.Ellipse(x + 0.09f, 0.4f, 0.09f, 0.22f);
                        c.Rect(x - 0.01f, 0.84f, x + 0.19f, 0.86f, true); // 탄피 띠
                    }
                    break;
                case "medical":
                    c = new Canvas(80, 80);
                    c.Rect(0.1f, 0.2f, 0.9f, 0.9f);
                    c.Rect(0.35f, 0.1f, 0.65f, 0.22f);                // 손잡이
                    c.Rect(0.42f, 0.32f, 0.58f, 0.8f, true);          // 십자 (빈칸)
                    c.Rect(0.26f, 0.48f, 0.74f, 0.64f, true);
                    break;
                case "food":
                    c = new Canvas(80, 80);
                    c.Rect(0.2f, 0.2f, 0.8f, 0.85f);                  // 통조림
                    c.Ellipse(0.5f, 0.2f, 0.3f, 0.08f);
                    c.Ellipse(0.5f, 0.85f, 0.3f, 0.08f);
                    c.Rect(0.2f, 0.42f, 0.8f, 0.46f, true);
                    c.Rect(0.2f, 0.62f, 0.8f, 0.66f, true);
                    break;
                case "drink":
                    c = new Canvas(64, 96);
                    c.Rect(0.4f, 0.04f, 0.6f, 0.16f);                 // 뚜껑
                    c.Poly(false, 0.4f, 0.16f, 0.6f, 0.16f, 0.8f, 0.34f, 0.8f, 0.96f, 0.2f, 0.96f, 0.2f, 0.34f);
                    c.Rect(0.2f, 0.5f, 0.8f, 0.54f, true);
                    break;
                case "armor":
                    c = new Canvas(80, 88);
                    c.Poly(false, 0.12f, 0.12f, 0.36f, 0.06f, 0.5f, 0.2f, 0.64f, 0.06f, 0.88f, 0.12f, 0.88f, 0.92f, 0.12f, 0.92f);
                    c.Ellipse(0.12f, 0.34f, 0.1f, 0.14f, true);       // 팔 구멍
                    c.Ellipse(0.88f, 0.34f, 0.1f, 0.14f, true);
                    c.Rect(0.22f, 0.56f, 0.78f, 0.6f, true);          // 판 경계
                    break;
                case "helmet":
                    c = new Canvas(88, 72);
                    c.Ellipse(0.5f, 0.68f, 0.4f, 0.56f);
                    c.Rect(0.0f, 0.68f, 1.0f, 1.0f, true);
                    c.Rect(0.04f, 0.66f, 0.96f, 0.8f);                // 챙
                    c.Rect(0.2f, 0.5f, 0.8f, 0.54f, true);
                    break;
                case "boots": // 목 긴 신발 한 짝 (옆에서 본 모양)
                    c = new Canvas(80, 80);
                    c.Rect(0.22f, 0.06f, 0.56f, 0.7f);                 // 목
                    c.Poly(false, 0.22f, 0.55f, 0.56f, 0.55f, 0.92f, 0.72f, 0.94f, 0.86f, 0.22f, 0.86f);
                    c.Ellipse(0.82f, 0.79f, 0.12f, 0.08f);             // 앞코
                    c.Rect(0.18f, 0.86f, 0.96f, 0.94f);                // 밑창
                    c.Rect(0.22f, 0.2f, 0.56f, 0.23f, true);           // 끈
                    c.Rect(0.22f, 0.34f, 0.56f, 0.37f, true);
                    break;
                case "backpack":
                    c = new Canvas(80, 88);
                    c.Ellipse(0.5f, 0.12f, 0.16f, 0.1f);
                    c.Ellipse(0.5f, 0.12f, 0.09f, 0.05f, true);       // 손잡이 고리
                    c.Rect(0.14f, 0.18f, 0.86f, 0.94f);
                    c.Ellipse(0.5f, 0.2f, 0.36f, 0.1f);
                    c.Rect(0.26f, 0.56f, 0.74f, 0.58f, true);         // 앞주머니
                    c.Rect(0.26f, 0.58f, 0.28f, 0.84f, true);
                    c.Rect(0.72f, 0.58f, 0.74f, 0.84f, true);
                    break;
                case "valuable":
                    c = new Canvas(80, 72);
                    c.Poly(false, 0.25f, 0.12f, 0.75f, 0.12f, 0.95f, 0.38f, 0.5f, 0.95f, 0.05f, 0.38f);
                    c.Rect(0.05f, 0.36f, 0.95f, 0.4f, true);          // 면 경계
                    c.Poly(true, 0.48f, 0.4f, 0.52f, 0.4f, 0.51f, 0.8f, 0.49f, 0.8f);
                    break;
                case "grenade":
                    c = new Canvas(72, 88);
                    c.Ellipse(0.5f, 0.62f, 0.34f, 0.32f);
                    c.Rect(0.38f, 0.18f, 0.62f, 0.34f);               // 신관
                    c.Poly(false, 0.6f, 0.2f, 0.9f, 0.3f, 0.86f, 0.36f, 0.6f, 0.3f); // 안전손잡이
                    c.Ellipse(0.3f, 0.16f, 0.08f, 0.07f);
                    c.Ellipse(0.3f, 0.16f, 0.04f, 0.035f, true);      // 안전핀 고리
                    break;
                case "knife": // 손잡이가 왼쪽, 날이 오른쪽
                    c = new Canvas(128, 48);
                    c.Rect(0.04f, 0.38f, 0.34f, 0.66f);              // 손잡이
                    c.Rect(0.34f, 0.24f, 0.38f, 0.8f);               // 코등이
                    c.Poly(false, 0.38f, 0.3f, 0.86f, 0.3f, 0.98f, 0.46f, 0.86f, 0.62f, 0.38f, 0.62f); // 날
                    break;
                case "sword": // 긴 칼
                    c = new Canvas(208, 48);
                    c.Rect(0.02f, 0.38f, 0.2f, 0.62f);
                    c.Rect(0.2f, 0.14f, 0.23f, 0.86f);
                    c.Poly(false, 0.23f, 0.36f, 0.92f, 0.36f, 1.0f, 0.5f, 0.92f, 0.64f, 0.23f, 0.64f);
                    break;
                case "bat": // 끝이 굵은 방망이
                    c = new Canvas(192, 48);
                    c.Ellipse(0.04f, 0.5f, 0.03f, 0.2f);
                    c.Poly(false, 0.04f, 0.4f, 0.4f, 0.4f, 0.96f, 0.26f, 0.96f, 0.74f, 0.4f, 0.6f, 0.04f, 0.6f);
                    c.Ellipse(0.95f, 0.5f, 0.04f, 0.24f);
                    break;
                case "knuckle": // 손가락 구멍 넷
                    c = new Canvas(80, 64);
                    c.Rect(0.06f, 0.2f, 0.94f, 0.62f);
                    for (int i = 0; i < 4; i++) c.Ellipse(0.18f + i * 0.21f, 0.41f, 0.07f, 0.11f, true);
                    c.Poly(false, 0.2f, 0.62f, 0.8f, 0.62f, 0.7f, 0.9f, 0.3f, 0.9f);
                    break;
                case "key":
                    c = new Canvas(112, 56);
                    c.Ellipse(0.2f, 0.5f, 0.16f, 0.32f);
                    c.Ellipse(0.2f, 0.5f, 0.07f, 0.14f, true);
                    c.Rect(0.34f, 0.42f, 0.95f, 0.58f);
                    c.Rect(0.72f, 0.58f, 0.78f, 0.8f);
                    c.Rect(0.84f, 0.58f, 0.9f, 0.74f);
                    break;
                case "optic":
                    c = new Canvas(128, 64);
                    c.Rect(0.18f, 0.3f, 0.82f, 0.56f);
                    c.Poly(false, 0.0f, 0.18f, 0.2f, 0.28f, 0.2f, 0.58f, 0.0f, 0.68f);
                    c.Poly(false, 1.0f, 0.22f, 0.8f, 0.3f, 0.8f, 0.56f, 1.0f, 0.64f);
                    c.Rect(0.4f, 0.12f, 0.58f, 0.3f);                 // 조절 나사
                    c.Rect(0.3f, 0.56f, 0.38f, 0.82f);                // 받침
                    c.Rect(0.62f, 0.56f, 0.7f, 0.82f);
                    break;
                case "mag":
                    c = new Canvas(64, 96);
                    c.Poly(false, 0.3f, 0.04f, 0.68f, 0.04f, 0.8f, 0.94f, 0.42f, 0.94f);
                    c.Rect(0.3f, 0.2f, 0.75f, 0.23f, true);
                    break;
                case "muzzle":
                    c = new Canvas(128, 56);
                    c.Rect(0.05f, 0.25f, 0.95f, 0.75f);
                    for (int i = 0; i < 4; i++) c.Rect(0.3f + i * 0.14f, 0.25f, 0.36f + i * 0.14f, 0.4f, true); // 구멍
                    c.Rect(0.0f, 0.38f, 0.1f, 0.62f);
                    break;
                default: // 재료: 톱니바퀴
                    c = new Canvas(80, 80);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        float cx = 0.5f + Mathf.Cos(a) * 0.36f, cy = 0.5f + Mathf.Sin(a) * 0.36f;
                        c.Ellipse(cx, cy, 0.09f, 0.09f);
                    }
                    c.Ellipse(0.5f, 0.5f, 0.36f, 0.36f);
                    c.Ellipse(0.5f, 0.5f, 0.13f, 0.13f, true);
                    break;
            }
            return c.ToTexture();
        }

        /// <summary>그림을 area 안에 비율을 지켜 맞춘 자리. side 는 남는 너비를 나누는 비율 (0 왼쪽, 0.5 가운데, 1 오른쪽).</summary>
        public static Rect Fit(Texture2D tex, bool rot, Rect area, float side = 0.5f)
        {
            float tw = rot ? tex.height : tex.width, th = rot ? tex.width : tex.height;
            float s = Mathf.Min(area.width / tw, area.height / th);
            return new Rect(area.x + (area.width - tw * s) * side, area.y + (area.height - th * s) * 0.5f, tw * s, th * s);
        }

        /// <summary>r 에 꼭 맞게 그린다 (<see cref="Fit"/> 로 구한 자리). 돌려 놓은 물건은 그림도 90도 돌린다.</summary>
        public static void Draw(Texture2D tex, bool rot, Rect r, Color tint)
        {
            if (r.width < 2 || r.height < 2) return;
            if (!rot)
            {
                GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
                return;
            }
            // 화면 배율이 걸린 GUI.matrix 안에서 돌려야 하므로 직접 곱한다
            var saved = GUI.matrix;
            Vector3 p = r.center;
            var flat = new Rect(p.x - r.height / 2f, p.y - r.width / 2f, r.height, r.width);
            GUI.matrix = saved * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, -90f), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one);
            GUI.DrawTexture(flat, tex, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
            GUI.matrix = saved;
        }
    }
}

using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Profile;
using UnityEngine;
using R = Dollcov.Core.Appearance.BodyRegions;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처 [외형] 탭: 육체 꾸미기 화면.
    /// 왼쪽 창은 부위 → 모양 → 수치, 오른쪽 창은 색과 손톱 꾸미기, 가운데는 3차원 미리보기.
    /// </summary>
    public sealed class BodyEditor
    {
        public enum View { Full, Face, Hands }

        /// <summary>뼈대 보기 전용 가까이 보기.</summary>
        public enum SkelView { Full, Head, Hand, Foot, Pelvis, Side }
        public SkelView SkelFocus = SkelView.Full;
        static readonly string[] s_SkelViews = { "전신", "머리", "손", "발", "골반", "옆" };

        /// <summary>0~3 육체 묶음, 4 손톱, 5 의상, 6 캐릭터 고르기 (탭 줄에서는 맨 앞)</summary>
        public int Tab = TabAvatar;
        public View Focus = View.Full;
        /// <summary>미리보기에서 의상 대신 기본 몸 덮개만 입힌다.</summary>
        public bool Bare;
        /// <summary>개발용: 세부 조각을 색으로 구분해 보여 준다.</summary>
        public bool Anatomy;
        /// <summary>개발용: 인형 대신 사람 뼈대 206개와 관절을 보여 준다.</summary>
        public bool Skeleton;
        /// <summary>뼈대 보기의 층: 뼈 → 근육 → 피부.</summary>
        public SkeletonView.Layer Layer = SkeletonView.Layer.Bone;
        static readonly string[] s_Layers = { "뼈", "근육", "피부" };
        /// <summary>근육 층에서 만든 근육 수·삼각형 수 (화면에 적는다).</summary>
        public int MuscleCount, MuscleTriangles, SkinTriangles;
        public string HairCredit;  // 지금 머리 모양의 출처 (CC BY 등, 없으면 null)
        /// <summary>뼈대 보기에서 만든 뼈·관절 수 (화면에 적는다).</summary>
        public int SkeletonBones, SkeletonJoints, SkeletonTriangles;
        public float SkeletonLikeness;
        public int SkeletonReal;
        public bool ShowHands => Tab == TabNails && Avatar == null;
        /// <summary>고른 완성형 외형 (자작 캐릭터면 null).</summary>
        AvatarDef Avatar => AvatarDatabase.Get(B.Avatar);

        public const int TabNails = 4, TabCostume = 5, TabAvatar = 6;
        static readonly string[] s_TabNames = { "머리", "상체", "하체", "피부·체형", "손톱", "의상", "캐릭터" };
        static readonly int[] s_TabOrder = { TabAvatar, 0, 1, 2, 3, TabNails, TabCostume };

        readonly System.Func<PlayerProfile> m_Profile;
        readonly System.Action m_Save;
        readonly System.Action m_Reset;
        readonly List<string> m_Undo = new List<string>();
        Vector2 m_LeftScroll, m_RightScroll;
        string m_FocusRegion = R.HairBack;
        int m_Finger = BodyPreset.Finger(1, 1);
        float m_DirtyAt = -1f;
        float m_LastSliderUndo = -10f;
        readonly System.Random m_Rng = new System.Random();

        public BodyEditor(System.Func<PlayerProfile> profile, System.Action save, System.Action reset)
        {
            m_Profile = profile;
            m_Save = save;
            m_Reset = reset;
        }

        PlayerProfile P => m_Profile();
        BodyPreset B => P.Body;

        /// <summary>매 프레임 부른다. 바뀐 뒤 잠깐 조용하면 저장한다 (끌기 중 계속 저장하지 않도록).</summary>
        public void Tick()
        {
            if (m_DirtyAt > 0 && Time.unscaledTime - m_DirtyAt > 0.6f && !Input.GetMouseButton(0))
            {
                m_DirtyAt = -1f;
                m_Save();
            }
        }

        public void SaveIfDirty()
        {
            if (m_DirtyAt > 0) { m_DirtyAt = -1f; m_Save(); }
        }

        // ── 바꾸기 (되돌리기·식별 규칙 검사를 함께) ─────────────────────────────

        void PushUndo()
        {
            m_Undo.Add(B.ToText());
            if (m_Undo.Count > 40) m_Undo.RemoveAt(0);
        }

        /// <summary>바꾸고, 플레이어가 쓸 수 없는 조합이면 되돌리고 이유를 알린다.</summary>
        void Change(System.Action<BodyPreset> act, bool undo = true)
        {
            string before = B.ToText();
            act(B);
            string why = B.PlayerViolation();
            if (why != null)
            {
                P.Body = BodyPreset.Parse(before);
                Notice.Show(why, UiStyle.Warn);
                return;
            }
            if (B.ToText() == before) return;
            if (undo) { m_Undo.Add(before); if (m_Undo.Count > 40) m_Undo.RemoveAt(0); }
            m_DirtyAt = Time.unscaledTime;
            Sfx.Play2D(Sfx.UiClick);
        }

        void Undo()
        {
            if (m_Undo.Count == 0) { Notice.Show("되돌릴 것이 없습니다", UiStyle.Muted); return; }
            P.Body = BodyPreset.Parse(m_Undo[m_Undo.Count - 1]);
            m_Undo.RemoveAt(m_Undo.Count - 1);
            m_DirtyAt = Time.unscaledTime;
        }

        // ── 무작위 ─────────────────────────────

        void RandomRegion(BodyPreset b, BodyRegion r)
        {
            var shapes = BodyDatabase.ShapesOf(r.Id, true);
            if (shapes.Count > 0) b.SetShape(r.Id, shapes[m_Rng.Next(shapes.Count)].Id);
            foreach (var p in r.Params)
                b.SetParam(p.Key, p.Labels != null ? m_Rng.Next(p.Labels.Length) : Mathf.Lerp(p.Min, p.Max, (float)m_Rng.NextDouble()));
        }

        int RandomColor(LookSlot slot, int fallback)
        {
            var l = LookDatabase.Colors(slot);
            return l.Count == 0 ? fallback : l[m_Rng.Next(l.Count)].Rgb;
        }

        void RandomGroup(BodyPreset b, BodyGroup g)
        {
            foreach (var r in R.InGroup(g)) RandomRegion(b, r);
            if (g == BodyGroup.Head)
            {
                b.Colors[BodyColors.Hair] = RandomColor(LookSlot.Hair, 0xFAA8C7);
                b.Colors[BodyColors.HairTip] = m_Rng.Next(3) == 0 ? RandomColor(LookSlot.Hair, -1) : -1;
                b.Colors[BodyColors.Iris] = RandomColor(LookSlot.Eyes, 0x4C8CF2);
                b.Colors[BodyColors.Iris2] = -1;
                b.Colors[BodyColors.Lips] = RandomColor(LookSlot.Lips, 0xD9727F);
                b.SetOddEye(m_Rng.Next(6) == 0);
                if (b.OddEye) b.SetIris(1, RandomColor(LookSlot.Eyes, 0xF2BF40));
            }
            if (g == BodyGroup.Skin) b.Colors[BodyColors.Skin] = RandomColor(LookSlot.Skin, 0xFFE3D1);
        }

        void RandomNails(BodyPreset b)
        {
            var pats = BodyDatabase.Options(BodyDatabase.NailPatterns);
            var fins = BodyDatabase.Options(BodyDatabase.NailFinishes);
            var art = new NailArt
            {
                Base = RandomColor(LookSlot.Nail, 0xF79AC0),
                Pattern = pats.Count > 0 ? pats[m_Rng.Next(pats.Count)].Id : "solid",
                PatternColor = RandomColor(LookSlot.Nail, 0xFFFFFF),
                Finish = fins.Count > 0 ? fins[m_Rng.Next(fins.Count)].Id : "gloss",
            };
            b.PaintAll(art);
            // 약지 하나는 포인트로
            var point = art.Clone();
            point.Charm = m_Rng.Next(2) == 0 ? "gem" : "star";
            b.Nails[BodyPreset.Finger(0, 3)] = point;
            b.Nails[BodyPreset.Finger(1, 3)] = point.Clone();
        }

        /// <summary>무작위로 바꾸되, 적 전용 조합이 나오면 다시 뽑는다.</summary>
        void Randomize(System.Action<BodyPreset> roll)
        {
            string before = B.ToText();
            for (int tries = 0; tries < 30; tries++)
            {
                var b = BodyPreset.Parse(before);
                roll(b);
                if (b.PlayerViolation() != null) continue;
                m_Undo.Add(before);
                P.Body = b;
                m_DirtyAt = Time.unscaledTime;
                Sfx.Play2D(Sfx.UiClick);
                return;
            }
        }

        // ── 그리기 ─────────────────────────────

        public void Draw(float W, float H)
        {
            var left = new Rect(24, 90, 640, H - 110);
            var right = new Rect(W - 604, 90, 580, H - 110);
            DrawLeft(left);
            DrawRight(right);
            DrawPreviewBar(new Rect(left.xMax + 16, H - 128, right.x - left.xMax - 32, 108));
        }

        void DrawTabs(Rect r)
        {
            float w = (r.width - 6 * 6) / 7f;
            for (int o = 0; o < s_TabOrder.Length; o++)
            {
                int i = s_TabOrder[o];
                var style = Tab == i ? UiStyle.TabOn : UiStyle.Tab;
                if (Sfx.Button(new Rect(r.x + o * (w + 6), r.y, w, r.height), "<size=15>" + s_TabNames[i] + "</size>", style) && Tab != i)
                {
                    Tab = i;
                    m_LeftScroll = m_RightScroll = Vector2.zero;
                    Focus = i == 0 ? View.Face : i == TabNails ? View.Hands : View.Full;
                    if (i == TabNails) Bare = false;
                    Sfx.Play2D(Sfx.UiClick);
                }
            }
        }

        void DrawLeft(Rect r)
        {
            UiStyle.PanelBox(r, "외형 꾸미기  <color=#99a><size=14>육체 · 손톱 · 의상</size></color>");
            DrawTabs(new Rect(r.x + 12, r.y + 44, r.width - 24, 40));
            var view = new Rect(r.x + 8, r.y + 94, r.width - 16, r.height - 102);

            if (Tab == TabAvatar) { DrawAvatars(view); return; }
            if (Avatar != null) { DrawAvatarNote(view); return; }
            if (Tab == TabCostume) { DrawCostume(view); return; }

            var regions = new List<BodyRegion>();
            if (Tab == TabNails) { regions.Add(R.Get(R.Hands)); regions.Add(R.Get(R.Nails)); }
            else
                foreach (var rg in R.InGroup((BodyGroup)Tab))
                    if (rg.Id != R.Nails && rg.Id != R.Hands || Tab == (int)BodyGroup.Upper) regions.Add(rg);

            float contentH = 0;
            foreach (var rg in regions) contentH += RegionHeight(rg, view.width - 28);
            m_LeftScroll = GUI.BeginScrollView(view, m_LeftScroll, new Rect(0, 0, view.width - 20, contentH + 10));
            float y = 0;
            foreach (var rg in regions)
            {
                float h = RegionHeight(rg, view.width - 28);
                DrawRegion(rg, new Rect(4, y, view.width - 28, h));
                y += h;
            }
            GUI.EndScrollView();
        }

        // ── 캐릭터 고르기 (자작 캐릭터 또는 완성형 외형) ─────────────────────────────

        void DrawAvatars(Rect r)
        {
            var all = AvatarDatabase.All;
            const float cardH = 132, gap = 8;
            float w = (r.width - 28 - gap) / 2f;
            int rows = (all.Count + 2) / 2;
            m_LeftScroll = GUI.BeginScrollView(r, m_LeftScroll, new Rect(0, 0, r.width - 20, 34 + rows * (cardH + gap)));
            GUI.Label(new Rect(6, 4, r.width - 30, 26), "<color=#99a>직접 꾸미는 자작 캐릭터와 무료 배포 외형 " + all.Count + "종 가운데 하나를 고릅니다.</color>", UiStyle.Small);
            for (int i = 0; i <= all.Count; i++)
            {
                var a = i == 0 ? null : all[i - 1];
                var b = new Rect(4 + (i % 2) * (w + gap), 34 + (i / 2) * (cardH + gap), w, cardH);
                bool on = Avatar == a;
                string ink = on ? "<color=#2a1220>" : "", inkEnd = on ? "</color>" : ""; // 고른 칸은 분홍 바탕이라 글을 어둡게
                if (Sfx.Button(b, GUIContent.none, Pick(on)) && !on) Choose(a);
                var pic = new Rect(b.x + 6, b.y + 6, 96, 120);
                UiStyle.Fill(pic, new Color(0.55f, 0.58f, 0.64f));
                var tex = a != null ? AvatarLibrary.Thumb(a) : null;
                if (tex != null) GUI.DrawTexture(pic, tex);
                else GUI.Label(new Rect(pic.x, pic.y + 40, pic.width, 40), "<size=18><color=#223>" + (a == null ? "자작" : "?") + "</color></size>", UiStyle.Center);
                if (on) UiStyle.Frame(pic, Color.white, 2);
                GUI.Label(new Rect(b.x + 110, b.y + 8, w - 116, 26), "<size=17>" + ink + (a == null ? "자작 캐릭터" : a.Name) + inkEnd + "</size>", UiStyle.Label);
                GUI.Label(new Rect(b.x + 110, b.y + 38, w - 116, 86), "<size=14>" + ink + (a == null ? "머리부터 발끝까지 직접 꾸미는 캐릭터" : a.Desc) + inkEnd + "</size>", UiStyle.Small);
            }
            GUI.EndScrollView();
        }

        void Choose(AvatarDef a)
        {
            if (a != null) Bare = Anatomy = false;
            Change(b => b.Avatar = a != null ? a.Id : "");
        }

        /// <summary>완성형 외형을 고른 채 꾸미기 탭을 열면 까닭과 돌아가는 단추를 보여 준다.</summary>
        void DrawAvatarNote(Rect r)
        {
            GUI.Label(new Rect(r.x + 16, r.y + 20, r.width - 32, 80), "지금은 '" + Avatar.Name + "' 외형입니다.\n<color=#99a>꾸미기는 자작 캐릭터에만 적용됩니다.</color>", UiStyle.Label);
            if (Sfx.Button(new Rect(r.x + 16, r.y + 110, 260, 40), "자작 캐릭터로 바꾸기", UiStyle.Button)) Choose(null);
        }

        const float ShapeH = 32, ParamH = 30;

        int ShapeRows(BodyRegion rg, float width)
        {
            var shapes = BodyDatabase.ShapesOf(rg.Id, true);
            int perRow = Mathf.Max(1, (int)((width - 110) / 128));
            return Mathf.Max(1, (shapes.Count + perRow - 1) / perRow);
        }

        float RegionHeight(BodyRegion rg, float width)
        {
            float h = 12 + ShapeRows(rg, width) * (ShapeH + 4) + rg.Params.Length * ParamH;
            if (rg.Id == R.Iris) h += 44 + (B.OddEye ? ShapeRows(rg, width) * (ShapeH + 4) + 26 : 0);
            return h + 8;
        }

        void DrawRegion(BodyRegion rg, Rect r)
        {
            UiStyle.Fill(new Rect(r.x, r.yMax - 2, r.width, 1), new Color(1, 1, 1, 0.06f));
            bool focused = m_FocusRegion == rg.Id;
            GUI.Label(new Rect(r.x + 6, r.y + 8, 100, 28), (focused ? "<color=#f9a0c0>" : "") + rg.Name + (focused ? "</color>" : ""), UiStyle.Label);
            float y = r.y + 6;

            if (rg.Id == R.Iris)
            {
                // 오드아이 체크박스
                bool odd = GUI.Toggle(new Rect(r.x + 110, y + 6, 24, 24), B.OddEye, GUIContent.none);
                GUI.Label(new Rect(r.x + 136, y + 4, 110, 28), "오드아이", UiStyle.Label);
                if (odd != B.OddEye) { m_FocusRegion = rg.Id; Change(b => b.SetOddEye(odd)); }
                if (B.OddEye && Sfx.Button(new Rect(r.x + 250, y + 2, 150, 32), "좌우 바꾸기", UiStyle.Button)) Change(b => b.SwapIris());
                GUI.Label(new Rect(r.x + 410, y + 6, r.width - 410, 26), B.OddEye ? "<color=#99a>눈동자를 좌우 따로</color>" : "<color=#99a>양쪽 같은 눈동자</color>", UiStyle.Small);
                y += 44;
                if (B.OddEye)
                {
                    GUI.Label(new Rect(r.x + 6, y + 6, 104, 26), "<color=#aab>왼쪽 무늬</color>", UiStyle.Small);
                    y = DrawShapeButtons(rg, r, y, B.Shape(R.Iris), id => Change(b => b.SetIris(0, pattern: id)));
                    GUI.Label(new Rect(r.x + 6, y + 6, 104, 26), "<color=#aab>오른쪽 무늬</color>", UiStyle.Small);
                    y = DrawShapeButtons(rg, r, y, B.IrisRightEffective.Pattern, id => Change(b => b.SetIris(1, pattern: id)));
                    return;
                }
            }
            y = DrawShapeButtons(rg, r, y, B.Shape(rg.Id), id => { m_FocusRegion = rg.Id; Change(b => b.SetShape(rg.Id, id)); });

            foreach (var p in rg.Params)
            {
                GUI.Label(new Rect(r.x + 30, y + 2, 90, 26), "<color=#aab>" + p.Name + "</color>", UiStyle.Small);
                float v = B.Param(p.Key);
                if (p.Labels != null)
                {
                    for (int i = 0; i < p.Labels.Length; i++)
                    {
                        var b = new Rect(r.x + 120 + i * 82, y, 78, 26);
                        if (Sfx.Button(b, "<size=15>" + p.Labels[i] + "</size>", Pick((int)v == i))) { int k = i; m_FocusRegion = rg.Id; Change(x => x.SetParam(p.Key, k)); }
                    }
                }
                else
                {
                    float nv = GUI.HorizontalSlider(new Rect(r.x + 124, y + 9, r.width - 220, 20), v, p.Min, p.Max);
                    GUI.Label(new Rect(r.xMax - 88, y + 2, 84, 26), Mathf.Approximately(p.Default, 0f) ? (v * (p.Max > 1f ? 1f : 1000f)).ToString("+0;-0;0") : (v * 100f).ToString("0") + "%", UiStyle.Small);
                    if (!Mathf.Approximately(nv, v))
                    {
                        bool undo = Time.unscaledTime - m_LastSliderUndo > 1f;
                        m_LastSliderUndo = Time.unscaledTime;
                        m_FocusRegion = rg.Id;
                        Change(x => x.SetParam(p.Key, nv), undo);
                    }
                }
                y += ParamH;
            }
        }

        /// <summary>고른 항목은 탭과 같이 분홍으로 찬 모양, 나머지는 보통 단추.</summary>
        static GUIStyle Pick(bool selected) => selected ? UiStyle.TabOn : UiStyle.Button;
        static GUIStyle s_SlotButton;

        float DrawShapeButtons(BodyRegion rg, Rect r, float y, string current, System.Action<string> pick)
        {
            var shapes = BodyDatabase.ShapesOf(rg.Id, true);
            int perRow = Mathf.Max(1, (int)((r.width - 110) / 128));
            for (int i = 0; i < shapes.Count; i++)
            {
                var b = new Rect(r.x + 110 + (i % perRow) * 128, y + (i / perRow) * (ShapeH + 4), 122, ShapeH);
                var s = shapes[i];
                if (Sfx.Button(b, "<size=16>" + s.Name + "</size>", Pick(s.Id == current))) pick(s.Id);
            }
            return y + Mathf.Max(1, (shapes.Count + perRow - 1) / perRow) * (ShapeH + 4);
        }

        // ── 오른쪽: 색과 손톱 ─────────────────────────────

        void DrawRight(Rect r)
        {
            if (Tab == TabAvatar || Avatar != null)
            {
                UiStyle.PanelBox(r, "고른 캐릭터");
                var a = Avatar;
                GUI.Label(new Rect(r.x + 16, r.y + 50, r.width - 32, 220), a == null
                    ? "<size=22>자작 캐릭터</size>\n\n<color=#aab>머리·상체·하체·피부·손톱·의상 탭에서\n모양과 색을 마음대로 꾸밀 수 있습니다.</color>"
                    : "<size=22>" + a.Name + "</size>\n" + a.Desc + "\n\n<color=#aab>출처: " + a.Credit + "\n\n완성된 모습이라 육체·손톱·의상 꾸미기는 적용되지 않습니다.\n꾸며 둔 자작 캐릭터는 그대로 남아 있습니다.\n겉모습만 바뀌고 성능과 맞는 크기는 같습니다.</color>", UiStyle.Small);
                DrawPresets(new Rect(r.x + 12, r.yMax - 210, r.width - 24, 200));
                return;
            }
            if (Tab == TabNails) { DrawNails(r); return; }
            UiStyle.PanelBox(r, Tab == TabCostume ? "의상" : "색");
            if (Tab == TabCostume)
            {
                GUI.Label(new Rect(r.x + 16, r.y + 50, r.width - 32, 160),
                    "<color=#aab>의상 자리 10개(머리·귀·목·상의·하의·속옷·팔·손·다리·발)에\n조각을 하나씩 입힙니다. 의상은 겉모습만 있고 방어 효과가 없습니다.\n방어 성능은 가방 화면의 방어구 칸(머리·몸통·신발)이 맡습니다.\n\n아래 [의상 벗기기] 를 켜면 기본 몸 덮개 차림으로\n몸 모양을 확인할 수 있습니다.</color>", UiStyle.Small);
                DrawPresets(new Rect(r.x + 12, r.yMax - 210, r.width - 24, 200));
                return;
            }
            var view = new Rect(r.x + 8, r.y + 42, r.width - 16, r.height - 260);
            m_RightScroll = GUI.BeginScrollView(view, m_RightScroll, new Rect(0, 0, view.width - 20, ColorsHeight()));
            float y = 0, w = view.width - 24;
            switch ((BodyGroup)Tab)
            {
                case BodyGroup.Head:
                    y = ColorRow(y, w, "머리색", LookSlot.Hair, B.HairColor, c => Change(b => b.Colors[BodyColors.Hair] = c));
                    y = ColorRow(y, w, "머리 끝색", LookSlot.Hair, B.Color(BodyColors.HairTip, -1), c => Change(b => b.Colors[BodyColors.HairTip] = c), "없음");
                    if (B.OddEye)
                    {
                        y = ColorRow(y, w, "왼쪽 눈동자", LookSlot.Eyes, B.IrisLeft.Color, c => Change(b => b.SetIris(0, c)));
                        y = ColorRow(y, w, "왼쪽 둘째 색", LookSlot.Eyes, B.Color(BodyColors.Iris2, -1), c => Change(b => b.Colors[BodyColors.Iris2] = c), "자동");
                        y = ColorRow(y, w, "오른쪽 눈동자", LookSlot.Eyes, B.IrisRightEffective.Color, c => Change(b => b.SetIris(1, c)));
                        y = ColorRow(y, w, "오른쪽 둘째 색", LookSlot.Eyes, B.IrisRightEffective.Color2, c => Change(b => b.SetIris(1, color2: c)));
                    }
                    else
                    {
                        y = ColorRow(y, w, "눈동자", LookSlot.Eyes, B.IrisLeft.Color, c => Change(b => b.SetIris(0, c)));
                        y = ColorRow(y, w, "둘째 색", LookSlot.Eyes, B.Color(BodyColors.Iris2, -1), c => Change(b => b.Colors[BodyColors.Iris2] = c), "자동");
                    }
                    y = ColorRow(y, w, "흰자", LookSlot.Sclera, B.Color(BodyColors.Sclera, 0xFFFFFF), c => Change(b => b.Colors[BodyColors.Sclera] = c));
                    y = ColorRow(y, w, "입술", LookSlot.Lips, B.Color(BodyColors.Lips, 0xD9727F), c => Change(b => b.Colors[BodyColors.Lips] = c));
                    y = ColorRow(y, w, "눈썹", LookSlot.Hair, B.Color(BodyColors.Brow, -1), c => Change(b => b.Colors[BodyColors.Brow] = c), "머리색");
                    y = ColorRow(y, w, "속눈썹", LookSlot.Hair, B.Color(BodyColors.Lash, -1), c => Change(b => b.Colors[BodyColors.Lash] = c), "머리색");
                    break;
                default:
                    y = ColorRow(y, w, "피부색", LookSlot.Skin, B.Color(BodyColors.Skin, 0xFFE3D1), c => Change(b => b.Colors[BodyColors.Skin] = c));
                    GUI.Label(new Rect(6, y + 6, w, 90), "<color=#99a>피부색은 얼굴, 목, 손, 맨다리에 한꺼번에 칠해집니다.\n적의 상징(붉게 빛나는 눈, 도자기 피부, 구체 관절)은\n둘 이상 함께 고를 수 없습니다.</color>", UiStyle.Small);
                    break;
            }
            GUI.EndScrollView();
            DrawPresets(new Rect(r.x + 12, r.yMax - 210, r.width - 24, 200));
        }

        float ColorsHeight() => (BodyGroup)Tab == BodyGroup.Head ? (B.OddEye ? 10 : 8) * 66 : 170;

        /// <summary>색 한 줄. none 을 주면 맨 앞에 "따라가기/없음" 칸이 생기고 그 값은 -1.</summary>
        float ColorRow(float y, float w, string label, LookSlot slot, int current, System.Action<int> pick, string none = null)
        {
            GUI.Label(new Rect(6, y + 2, w, 24), label + "  <color=#99a><size=13>" + ColorName(slot, current, none) + "</size></color>", UiStyle.Small);
            float x = 6;
            float sy = y + 28;
            if (none != null)
            {
                var b = new Rect(x, sy, 60, 30);
                if (Sfx.Button(b, "<size=13>" + none + "</size>", Pick(current < 0))) pick(-1);
                x += 66;
            }
            foreach (var c in LookDatabase.Colors(slot))
            {
                if (x + 38 > w) break;
                var b = new Rect(x, sy, 34, 30);
                UiStyle.Fill(b, Mats.Hex(c.Rgb));
                if (c.Rgb == current) UiStyle.Frame(b, Color.white, 3);
                if (Sfx.Button(b, GUIContent.none, GUIStyle.none)) pick(c.Rgb);
                x += 40;
            }
            return y + 66;
        }

        static string ColorName(LookSlot slot, int rgb, string none)
        {
            if (rgb < 0) return none ?? "";
            foreach (var c in LookDatabase.Colors(slot)) if (c.Rgb == rgb) return c.Name;
            return "#" + rgb.ToString("X6");
        }

        // ── 손톱 꾸미기 창 ─────────────────────────────

        void DrawNails(Rect r)
        {
            UiStyle.PanelBox(r, "손톱 꾸미기  <color=#99a><size=14>손가락을 눌러 고르기</size></color>");
            var hands = new Rect(r.x + 12, r.y + 44, r.width - 24, 250);
            UiStyle.Fill(hands, new Color(0.03f, 0.03f, 0.04f, 0.6f));
            DrawHand2D(new Rect(hands.x + 10, hands.y + 6, hands.width / 2 - 20, hands.height - 12), 0);
            DrawHand2D(new Rect(hands.center.x + 10, hands.y + 6, hands.width / 2 - 20, hands.height - 12), 1);

            int hand = m_Finger / 5, finger = m_Finger % 5;
            var art = B.Nails[m_Finger];
            float y = hands.yMax + 8, x = r.x + 16, w = r.width - 32;
            GUI.Label(new Rect(x, y, w, 26), "편집 중: <b>" + BodyPreset.HandNames[hand] + " " + BodyPreset.FingerNames[finger] + "</b>  <color=#99a><size=13>(이 손가락만 바뀝니다)</size></color>", UiStyle.Small);
            y += 30;

            // 칠하기 도구
            float bw = (w - 18) / 4f;
            if (Sfx.Button(new Rect(x, y, bw, 30), "<size=15>모두 칠하기</size>", UiStyle.Button)) Change(b => b.PaintAll(art));
            if (Sfx.Button(new Rect(x + (bw + 6), y, bw, 30), "<size=15>" + BodyPreset.HandNames[hand] + "만</size>", UiStyle.Button)) Change(b => b.PaintHand(hand, art));
            if (Sfx.Button(new Rect(x + (bw + 6) * 2, y, bw, 30), "<size=15>반대 손에 복사</size>", UiStyle.Button)) Change(b => b.MirrorNails(hand));
            if (Sfx.Button(new Rect(x + (bw + 6) * 3, y, bw, 30), "<size=15>무작위</size>", UiStyle.Button)) Randomize(RandomNails);
            y += 38;

            var view = new Rect(r.x + 8, y, r.width - 16, r.yMax - 218 - y);
            m_RightScroll = GUI.BeginScrollView(view, m_RightScroll, new Rect(0, 0, view.width - 20, 66 * 2 + 4 * 40 + 20));
            float sy = 0, sw = view.width - 24;
            sy = ColorRow(sy, sw, "바탕색", LookSlot.Nail, art.Base, c => EditNail(n => n.Base = c), "맨 손톱");
            sy = OptionRow(sy, sw, "무늬", BodyDatabase.NailPatterns, art.Pattern, id => EditNail(n => n.Pattern = id));
            sy = ColorRow(sy, sw, "무늬색", LookSlot.Nail, art.PatternColor, c => EditNail(n => n.PatternColor = c));
            sy = OptionRow(sy, sw, "마감", BodyDatabase.NailFinishes, art.Finish, id => EditNail(n => n.Finish = id));
            sy = OptionRow(sy, sw, "장식", BodyDatabase.NailCharms, art.Charm, id => EditNail(n => n.Charm = id));
            GUI.EndScrollView();
            DrawPresets(new Rect(r.x + 12, r.yMax - 210, r.width - 24, 200));
        }

        void EditNail(System.Action<NailArt> act)
        {
            int f = m_Finger;
            Change(b =>
            {
                var n = b.Nails[f].Clone();
                act(n);
                // 맨 손톱에 무늬만 고르면 바탕을 분홍으로 칠해 준다
                if (n.Base < 0 && (n.Pattern != b.Nails[f].Pattern)) n.Base = 0xF79AC0;
                b.Nails[f] = n;
            });
        }

        float OptionRow(float y, float w, string label, string table, string current, System.Action<string> pick)
        {
            var opts = BodyDatabase.Options(table);
            GUI.Label(new Rect(6, y + 6, 60, 26), label, UiStyle.Small);
            int perRow = Mathf.Max(1, (int)((w - 66) / 102));
            for (int i = 0; i < opts.Count; i++)
            {
                var b = new Rect(66 + (i % perRow) * 102, y + (i / perRow) * 34, 98, 30);
                if (Sfx.Button(b, "<size=14>" + opts[i].Name + "</size>", Pick(opts[i].Id == (current ?? "")))) pick(opts[i].Id);
            }
            return y + Mathf.Max(1, (opts.Count + perRow - 1) / perRow) * 34 + 6;
        }

        // 손 그림: 손등이 보이게, 손가락은 위로. 왼손은 엄지가 오른쪽, 오른손은 엄지가 왼쪽.
        static readonly float[] s_FingerH = { 0.42f, 0.62f, 0.7f, 0.64f, 0.5f };

        void DrawHand2D(Rect r, int hand)
        {
            var skin = Mats.Hex(B.Color(BodyColors.Skin, 0xFFE3D1));
            var palm = new Rect(r.x + r.width * 0.18f, r.y + r.height * 0.52f, r.width * 0.62f, r.height * 0.44f);
            UiStyle.Fill(palm, skin);
            GUI.Label(new Rect(r.x, r.yMax - 22, r.width, 22), "<color=#557><size=13>" + BodyPreset.HandNames[hand] + "</size></color>", UiStyle.Center);
            float fw = palm.width / 4f;
            for (int f = 0; f < 5; f++)
            {
                Rect fr;
                if (f == 0)
                {
                    // 엄지는 안쪽 옆으로
                    float th = r.height * s_FingerH[0];
                    fr = hand == 0 ? new Rect(palm.xMax + 2, palm.y + palm.height * 0.1f - th * 0.35f, fw * 0.95f, th)
                                   : new Rect(palm.x - fw * 0.95f - 2, palm.y + palm.height * 0.1f - th * 0.35f, fw * 0.95f, th);
                }
                else
                {
                    // 왼손: 검지가 엄지 쪽(오른쪽)부터 / 오른손: 검지가 왼쪽부터
                    int col = hand == 0 ? 4 - f : f - 1;
                    float fh = r.height * s_FingerH[f];
                    fr = new Rect(palm.x + col * fw + 2, palm.y - fh + 6, fw - 4, fh);
                }
                UiStyle.Fill(fr, skin);
                int idx = BodyPreset.Finger(hand, f);
                var nail = new Rect(fr.x + fr.width * 0.14f, fr.y + 4, fr.width * 0.72f, Mathf.Min(fr.height * 0.36f, 46f) * Mathf.Lerp(0.85f, 1.25f, Mathf.InverseLerp(0.7f, 1.6f, B.Param("nails.length"))));
                DrawNail2D(nail, B.Nails[idx], skin);
                if (idx == m_Finger) UiStyle.Frame(new Rect(fr.x - 3, fr.y - 3, fr.width + 6, fr.height + 6), UiStyle.Accent, 3);
                if (Sfx.Button(fr, GUIContent.none, GUIStyle.none)) { m_Finger = idx; Sfx.Play2D(Sfx.UiClick); }
            }
        }

        void DrawNail2D(Rect n, NailArt a, Color skin)
        {
            var baseC = a.Base < 0 ? Color.Lerp(skin, new Color(1f, 0.85f, 0.86f), 0.5f) : Mats.Hex(a.Base);
            var pat = Mats.Hex(a.PatternColor);
            if (a.Base < 0 || a.Pattern == "solid") UiStyle.Fill(n, baseC);
            else switch (a.Pattern)
            {
                case "french":
                    UiStyle.Fill(n, baseC);
                    UiStyle.Fill(new Rect(n.x, n.y, n.width, n.height * 0.34f), pat);
                    break;
                case "gradient":
                    for (int i = 0; i < 6; i++)
                        UiStyle.Fill(new Rect(n.x, n.y + n.height * i / 6f, n.width, n.height / 6f + 1), Color.Lerp(pat, baseC, i / 5f));
                    break;
                case "half":
                    UiStyle.Fill(new Rect(n.x, n.y, n.width / 2, n.height), baseC);
                    UiStyle.Fill(new Rect(n.center.x, n.y, n.width / 2, n.height), pat);
                    break;
                case "dots":
                    UiStyle.Fill(n, baseC);
                    UiStyle.Fill(new Rect(n.x + n.width * 0.2f, n.y + n.height * 0.25f, 5, 5), pat);
                    UiStyle.Fill(new Rect(n.x + n.width * 0.6f, n.y + n.height * 0.6f, 5, 5), pat);
                    break;
                case "stripe":
                    UiStyle.Fill(n, baseC);
                    UiStyle.Fill(new Rect(n.x, n.center.y - 2, n.width, 4), pat);
                    break;
                case "heart":
                case "star":
                    UiStyle.Fill(n, baseC);
                    GUI.Label(n, "<color=#" + ColorUtility.ToHtmlStringRGB(pat) + ">" + (a.Pattern == "heart" ? "♥" : "★") + "</color>", UiStyle.Center);
                    break;
                default: UiStyle.Fill(n, baseC); break;
            }
            // 마감
            if (a.Base >= 0)
            {
                if (a.Finish == "gloss" || a.Finish == "metal") UiStyle.Fill(new Rect(n.x + 3, n.y + 3, 3, n.height * 0.5f), new Color(1, 1, 1, a.Finish == "metal" ? 0.75f : 0.45f));
                if (a.Finish == "glitter")
                    for (int i = 0; i < 4; i++) UiStyle.Fill(new Rect(n.x + n.width * (0.15f + 0.22f * i), n.y + n.height * (0.2f + 0.18f * (i % 3)), 2, 2), Color.white);
            }
            UiStyle.Frame(n, new Color(0, 0, 0, 0.25f));
            // 장식
            if (!string.IsNullOrEmpty(a.Charm))
            {
                string sym = a.Charm == "gem" ? "<color=#9ef>◆</color>" : a.Charm == "pearl" ? "<color=#fff>●</color>" : a.Charm == "ribbon" ? "<color=#f7a>ʚɞ</color>" : "<color=#fd5>★</color>";
                GUI.Label(new Rect(n.x - 10, n.yMax - 12, n.width + 20, 22), "<size=14>" + sym + "</size>", UiStyle.Center);
            }
        }

        // ── 의상 (자리 10개) ─────────────────────────────

        /// <summary>한 자리의 단추 줄 수 ("없음" 포함).</summary>
        static int WearRows(OutfitSlot slot, float width)
        {
            int perRow = Mathf.Max(1, (int)((width - 100) / 124));
            int n = OutfitDatabase.InSlot(slot).Count + 1;
            return (n + perRow - 1) / perRow;
        }

        void DrawCostume(Rect r)
        {
            // 의상은 겉모습만 정한다. 방어구(머리·몸통·신발)를 입어도 겉모습은 여기서 고른 의상 그대로다
            float w = r.width - 28;
            float contentH = 74 + 30;
            foreach (OutfitSlot slot in System.Enum.GetValues(typeof(OutfitSlot))) contentH += WearRows(slot, w) * 38 + 6;
            contentH += 60 + 50;
            m_LeftScroll = GUI.BeginScrollView(r, m_LeftScroll, new Rect(0, 0, r.width - 20, contentH));
            float x = 10, y = 6;
            GUI.Label(new Rect(x, y + 4, 120, 26), "옷 색", UiStyle.Label);
            for (int i = 0; i < DollVisual.OutfitColors.Length; i++)
            {
                var b = new Rect(x + 100 + i * 58, y, 50, 34);
                UiStyle.Fill(b, DollVisual.OutfitColors[i]);
                if (P.OutfitColorIndex == i) UiStyle.Frame(b, Color.white, 3);
                if (Sfx.Button(b, GUIContent.none, GUIStyle.none)) { P.OutfitColorIndex = i; m_DirtyAt = Time.unscaledTime; }
            }
            GUI.Label(new Rect(x + 100, y + 38, 400, 24), DollVisual.OutfitColorNames[P.OutfitColorIndex % DollVisual.OutfitColorNames.Length], UiStyle.Small);
            y += 74;
            GUI.Label(new Rect(x, y, w, 24), "<color=#99a>의상은 겉모습만 바꿉니다. 방어구를 입어도 의상은 그대로 보입니다.</color>", UiStyle.Small);
            y += 30;
            if (P.Wear == null) P.Wear = Dollcov.Core.Appearance.Outfit.Default();
            int perRow = Mathf.Max(1, (int)((w - 100) / 124));
            foreach (OutfitSlot slot in System.Enum.GetValues(typeof(OutfitSlot)))
            {
                GUI.Label(new Rect(x, y + 4, 96, 26), OutfitSlots.Name(slot), UiStyle.Label);
                var pieces = OutfitDatabase.InSlot(slot);
                string worn = P.Wear.Get(slot);
                for (int i = 0; i <= pieces.Count; i++)
                {
                    var piece = i == 0 ? null : pieces[i - 1];
                    var b = new Rect(x + 100 + (i % perRow) * 124, y + (i / perRow) * 38, 118, 32);
                    bool on = piece == null ? worn == null : worn == piece.Id;
                    if (Sfx.Button(b, "<size=14>" + (piece == null ? "없음" : piece.Name) + "</size>", Pick(on)) && !on)
                    {
                        P.Wear.Set(slot, piece?.Id);
                        m_DirtyAt = Time.unscaledTime;
                    }
                }
                y += WearRows(slot, w) * 38 + 6;
            }
            y += 10;
            GUI.Label(new Rect(x, y + 4, 120, 26), "이름", UiStyle.Label);
            var newName = GUI.TextField(new Rect(x + 100, y, 240, 32), P.Name, 12, UiStyle.TextField);
            if (newName != P.Name) { P.Name = newName; m_DirtyAt = Time.unscaledTime; }
            y += 50;
            if (Sfx.Button(new Rect(x, y, 220, 36), "처음부터 다시", UiStyle.Button)) m_Reset();
            if (Sfx.Button(new Rect(x + 230, y, 220, 36), "기본 의상으로", UiStyle.Button))
            {
                P.Wear = Dollcov.Core.Appearance.Outfit.Default();
                m_DirtyAt = Time.unscaledTime;
            }
            GUI.EndScrollView();
        }

        // ── 저장 칸, 무작위, 되돌리기 ─────────────────────────────

        void DrawPresets(Rect r)
        {
            UiStyle.Fill(r, new Color(0.03f, 0.03f, 0.04f, 0.6f));
            float x = r.x + 10, y = r.y + 8, w = r.width - 20;
            GUI.Label(new Rect(x, y, 80, 26), "무작위", UiStyle.Small);
            float bw = (w - 80 - 12) / 3f;
            string regionName = R.Get(m_FocusRegion)?.Name ?? "부위";
            bool body = Tab < TabNails && Avatar == null;
            GUI.enabled = body;
            if (Sfx.Button(new Rect(x + 80, y, bw, 30), "<size=14>" + regionName + "만</size>", UiStyle.Button))
                Randomize(b => RandomRegion(b, R.Get(m_FocusRegion)));
            if (Sfx.Button(new Rect(x + 80 + bw + 6, y, bw, 30), "<size=14>" + (Tab < TabNails ? R.GroupNames[Tab] : "탭") + " 전체</size>", UiStyle.Button))
                Randomize(b => RandomGroup(b, (BodyGroup)Tab));
            GUI.enabled = Avatar == null; // 완성형 외형은 무작위로 꾸밀 것이 없다
            if (Sfx.Button(new Rect(x + 80 + (bw + 6) * 2, y, bw, 30), "<size=14>몸 전체</size>", UiStyle.Button))
                Randomize(b => { for (int g = 0; g < 4; g++) RandomGroup(b, (BodyGroup)g); });
            GUI.enabled = true;
            y += 40;

            GUI.Label(new Rect(x, y + 4, 80, 26), "저장 칸", UiStyle.Small);
            for (int i = 0; i < P.BodySlots.Length; i++)
            {
                float sx = x + 80 + i * ((w - 80) / 3f);
                float sw = (w - 80) / 3f - 6;
                bool has = !string.IsNullOrEmpty(P.BodySlots[i]);
                UiStyle.Fill(new Rect(sx, y, sw, 70), new Color(1, 1, 1, 0.05f));
                GUI.Label(new Rect(sx + 6, y + 2, sw, 22), "<size=13>" + (i + 1) + "번 " + (has ? "<color=#9c9>저장됨</color>" : "<color=#777>비어 있음</color>") + "</size>", UiStyle.Small);
                // 칸이 좁아 '불러오기' 글이 잘리지 않게: 저장 단추는 좁게, 불러오기는 넓게, 단추 안쪽 여백은 줄임
                if (s_SlotButton == null) s_SlotButton = new GUIStyle(UiStyle.Button) { padding = new RectOffset(1, 1, 2, 2), clipping = TextClipping.Overflow };
                float saveW = Mathf.Round((sw - 10) * 0.4f), loadW = sw - 10 - saveW;
                if (Sfx.Button(new Rect(sx + 4, y + 30, saveW, 34), "<size=14>저장</size>", s_SlotButton))
                {
                    P.BodySlots[i] = B.ToText();
                    m_DirtyAt = Time.unscaledTime;
                    Notice.Show((i + 1) + "번 칸에 저장했습니다", UiStyle.Good);
                }
                GUI.enabled = has;
                if (Sfx.Button(new Rect(sx + 6 + saveW, y + 30, loadW, 34), "<size=14>불러오기</size>", s_SlotButton))
                {
                    PushUndo();
                    P.Body = BodyPreset.Parse(P.BodySlots[i]);
                    m_DirtyAt = Time.unscaledTime;
                }
                GUI.enabled = true;
            }
            y += 82;
            if (Sfx.Button(new Rect(x, y, 160, 34), "<size=15>되돌리기 (" + m_Undo.Count + ")</size>", UiStyle.Button)) Undo();
            if (Sfx.Button(new Rect(x + 170, y, 160, 34), "<size=15>기본 모습</size>", UiStyle.Button)) { PushUndo(); P.Body = BodyPreset.PlayerDefault(); m_DirtyAt = Time.unscaledTime; }
        }

        // ── 미리보기 조작 (가운데 아래) ─────────────────────────────

        void DrawPreviewBar(Rect r)
        {
            UiStyle.Fill(r, new Color(0.04f, 0.04f, 0.05f, 0.7f));
            string[] views = { "전신", "얼굴", "손" };
            float bw = 90;
            GUI.Label(new Rect(r.x + 12, r.y + 12, 60, 26), Skeleton ? "층" : "보기", UiStyle.Small);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 64 + i * (bw + 6), r.y + 8, bw, 34);
                if (Skeleton)
                {
                    if (Sfx.Button(b, s_Layers[i], (int)Layer == i ? UiStyle.TabOn : UiStyle.Tab)) Layer = (SkeletonView.Layer)i;
                }
                else if (Sfx.Button(b, views[i], (int)Focus == i ? UiStyle.TabOn : UiStyle.Tab)) Focus = (View)i;
            }
            if (Skeleton)
            {
                // 뼈대 가까이 보기
                for (int i = 0; i < s_SkelViews.Length; i++)
                {
                    var b = new Rect(r.x + 64 + i * 66, r.y + 52, 62, 30);
                    if (Sfx.Button(b, "<size=15>" + s_SkelViews[i] + "</size>", (int)SkelFocus == i ? UiStyle.TabOn : UiStyle.Tab)) SkelFocus = (SkelView)i;
                }
                string info = Layer == SkeletonView.Layer.Bone
                    ? "실제 모형 " + SkeletonReal + "개 · 삼각형 " + SkeletonTriangles.ToString("N0") + "\n자료: BodyParts3D (CC BY 4.0)"
                    : Layer == SkeletonView.Layer.Muscle
                    ? "근육 " + MuscleCount + "개 · 삼각형 " + MuscleTriangles.ToString("N0") + "\n자료: BodyParts3D (CC BY 4.0)"
                    : "피부 삼각형 " + SkinTriangles.ToString("N0") + "\n자료: VRoid 기본 여성 몸 (CC0)" + (HairCredit != null ? "\n" + HairCredit : "");
                GUI.Label(new Rect(r.x + 64 + 6 * 66 + 6, r.y + 50, r.xMax - (r.x + 64 + 6 * 66 + 8), 58),
                    "<size=12><color=#99a>" + info + "</color></size>", UiStyle.Small);
            }
            else if (Avatar == null)
            {
                bool bare = GUI.Toggle(new Rect(r.x + 64, r.y + 60, 24, 24), Bare, GUIContent.none);
                GUI.Label(new Rect(r.x + 92, r.y + 57, 360, 28), "의상 벗기기 <color=#99a><size=13>(기본 몸 덮개 차림)</size></color>", UiStyle.Small);
                if (bare != Bare) Bare = bare;
                bool an = GUI.Toggle(new Rect(r.x + 400, r.y + 60, 24, 24), Anatomy, GUIContent.none);
                GUI.Label(new Rect(r.x + 428, r.y + 57, r.width - 430, 28), "세부 조각 보기 <color=#99a><size=13>(개발용)</size></color>", UiStyle.Small);
                if (an != Anatomy) Anatomy = an;
            }
            float sx = r.x + 64 + 3 * (bw + 6) + 10;
            bool sk = GUI.Toggle(new Rect(sx, r.y + 14, 24, 24), Skeleton, GUIContent.none);
            GUI.Label(new Rect(sx + 28, r.y + 4, r.xMax - sx - 30, 44), Skeleton
                ? "뼈대 보기 <color=#99a><size=13>(개발용)</size></color>\n<size=13><color=#f9a0c0>뼈 " + Dollcov.Core.Anatomy.HumanSkeleton.AdultBoneCount + "개 중 " + SkeletonBones + "개 · 관절 " + SkeletonJoints + "개</color></size>"
                : "뼈대 보기 <color=#99a><size=13>(개발용)</size></color>\n<color=#99a><size=13>끌어서 돌려 보기 · 자동 저장</size></color>", UiStyle.Small);
            if (sk != Skeleton) Skeleton = sk;
        }
    }
}

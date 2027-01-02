using System.Collections.Generic;
using Dollcov.Core.Appearance;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 상황에 따라 잠깐 덮어쓰는 표정. 무엇이 먼저인지와 모양은 Core.Appearance.Expressions 가 정한다.
    /// 저장된 기본 표정은 그대로 두고 눈·입의 그림과 눈썹·눈의 놓인 자리만 바꿨다가 되돌린다.
    /// 그림은 FacePaint 가 한 장씩만 그려 모든 인형이 나눠 쓴다 (가늘게 뜬 눈은 새 그림 없이 세로로 눌러 만든다).
    /// 완성형 외형은 눈 감기 변형만 있어 눈만 감고 가늘게 뜬다.
    /// </summary>
    public partial class DollVisual
    {
        /// <summary>화면에서 머리가 이보다 작으면(점) 표정을 바꾸지 않는다.</summary>
        const float FaceMinPixels = 14f;
        const float FaceCheckEvery = 0.25f;
        /// <summary>머리가 이보다 작으면 두어 점밖에 안 되는 눈썹·입·홍조를 그리지 않는다 (다시 그리는 크기는 조금 더 크게 잡아 깜박이지 않게).</summary>
        const float FaceHidePixels = 9f, FaceShowPixels = 10f;

        /// <summary>개발용 (화면 찍기 도구): 모든 인형이 이 표정을 짓는다. null 이면 원래대로.</summary>
        public static Mood? TestMood;

        struct FacePart { public Transform T; public Vector3 Pos, Scale; public float Yaw, Roll; }

        readonly Renderer[] m_EyeR = new Renderer[2];
        readonly FacePart[] m_EyeAt = new FacePart[2], m_BrowAt = new FacePart[2];
        readonly GameObject[] m_EyeGlow = new GameObject[2];
        /// <summary>눈 재질: [그림 종류 * 2 + 쪽]. 뜬 눈과 감은 눈은 처음부터, 나머지는 처음 쓸 때 채운다.</summary>
        readonly Material[] m_EyeMats = new Material[8];
        readonly FacePaint.EyeSpec[] m_EyeSpec = new FacePaint.EyeSpec[2];
        Renderer m_MouthR;
        Material m_MouthBase;
        string m_MouthShape;
        Color m_Lips;

        Mood m_Mood;
        EyeArt m_EyeShown;
        string m_MouthShown;
        float m_FaceOpen = 1f, m_FaceTilt, m_FaceLift, m_FaceLid;
        float m_NextBlink, m_BlinkEnd, m_NextFaceCheck;
        bool m_FaceNear = true, m_Weary, m_FaceTiny;
        /// <summary>멀면 감추는 얼굴 그림 (눈은 늘 그린다).</summary>
        readonly List<Renderer> m_FaceSmall = new List<Renderer>();
        float m_PainUntil, m_EffortUntil, m_SmileUntil, m_JoyUntil;

        /// <summary>잠깐 웃는다 (은신처의 대화). joy 면 눈웃음까지 활짝 (선물).</summary>
        public void Smile(float seconds, bool joy = false)
        {
            if (joy) m_JoyUntil = Time.time + seconds;
            else m_SmileUntil = Time.time + seconds;
        }

        Mood CurrentMood()
        {
            if (TestMood.HasValue) return TestMood.Value;
            float t = Time.time;
            return Expressions.Pick(new MoodCue
            {
                Down = m_Dead,
                Hit = t < m_PainUntil,
                Treating = m_Healing || (m_Owner != null && m_Owner.IsTreating),
                Reloading = m_Owner != null && m_Owner.IsReloadingGun,
                Aiming = m_AimTarget || m_NadeAiming || t < m_ReadyUntil || t < m_EffortUntil,
                Joyful = t < m_JoyUntil,
                Smiling = t < m_SmileUntil,
                Weary = m_Weary,
                Asleep = Sleeping,
            });
        }

        /// <summary>얼굴이 화면에서 알아볼 만큼 큰지 (확대한 조준경으로 보면 멀어도 크다).</summary>
        bool FaceInSight()
        {
            float size = HeadPixels();
            ShowSmallFace(size >= (m_FaceTiny ? FaceShowPixels : FaceHidePixels));
            var seen = m_AvatarSkin != null ? m_AvatarSkin : m_EyeR[0];
            return seen != null && seen.isVisible && size >= FaceMinPixels;
        }

        /// <summary>화면에서 머리의 지름 (점).</summary>
        float HeadPixels()
        {
            var cam = Camera.main;
            if (cam == null) return float.MaxValue;
            float d = Vector3.Distance(cam.transform.position, m_Head.position);
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.1f, d);
            return m_HeadR * Screen.height / half;
        }

        void ShowSmallFace(bool on)
        {
            if (on != m_FaceTiny) return;
            m_FaceTiny = !on;
            foreach (var r in m_FaceSmall) if (r != null) r.enabled = on;
        }

        void UpdateFace(float dt)
        {
            float t = Time.time;
            if (t >= m_NextFaceCheck)
            {
                // 인형마다 다른 때에 살피도록 간격을 조금 흩는다
                m_NextFaceCheck = t + FaceCheckEvery * Random.Range(0.85f, 1.15f);
                bool was = m_FaceNear;
                m_FaceNear = FaceInSight();
                if (m_FaceNear) m_Weary = m_Owner != null && Expressions.IsWeary(m_Owner.Health, m_Weary);
                if (m_FaceNear && !was) dt = 1f; // 다시 보이는 첫 순간에는 옮겨 가는 모습 없이 곧바로 맞춘다
            }
            if (!m_FaceNear) return;

            m_Mood = CurrentMood();
            var look = Expressions.Look(m_Mood);

            // 깜빡임
            bool shut = false;
            if (!look.Blinks) m_BlinkEnd = 0f;
            else if (t < m_BlinkEnd) shut = true;
            else if (t > m_NextBlink)
            {
                shut = true;
                m_BlinkEnd = t + (m_Mood == Mood.Weary ? Expressions.WearyBlinkTime : Expressions.BlinkTime);
                m_NextBlink = t + Random.Range(Expressions.BlinkMin, Expressions.BlinkMax);
            }

            if (m_AvatarSkin != null)
            {
                float lid = shut ? 1f : Mathf.MoveTowards(m_FaceLid, look.LidOnly, dt * 10f);
                if (!Mathf.Approximately(lid, m_FaceLid)) m_AvatarSkin.SetBlendShapeWeight(0, lid * 100f);
                m_FaceLid = lid;
                return;
            }
            if (m_EyeR[0] == null) return;

            var art = shut ? EyeArt.Closed : look.Eyes;
            if (art != m_EyeShown) ShowEyes(art);
            if (look.Mouth != m_MouthShown)
            {
                m_MouthShown = look.Mouth;
                m_MouthR.sharedMaterial = look.Mouth == null ? m_MouthBase : FacePaint.Material(FacePaint.Mouth(m_MouthShape, look.Mouth, m_Lips));
            }

            float open = Mathf.MoveTowards(m_FaceOpen, look.Open, dt * 4f);
            float tilt = Mathf.MoveTowards(m_FaceTilt, look.BrowTilt, dt * 220f);
            float lift = Mathf.MoveTowards(m_FaceLift, look.BrowLift, dt * 0.08f);
            if (open == m_FaceOpen && tilt == m_FaceTilt && lift == m_FaceLift) return;
            m_FaceOpen = open; m_FaceTilt = tilt; m_FaceLift = lift;
            PlaceFace();
        }

        void ShowEyes(EyeArt art)
        {
            m_EyeShown = art;
            for (int side = 0; side < 2; side++)
            {
                m_EyeR[side].sharedMaterial = EyeMat(art, side);
                // 눈을 감으면 눈동자의 빛도 가린다
                if (m_EyeGlow[side] != null) m_EyeGlow[side].SetActive(art == EyeArt.Open);
            }
        }

        Material EyeMat(EyeArt art, int side)
        {
            int i = (int)art * 2 + side;
            if (m_EyeMats[i] != null) return m_EyeMats[i];
            var spec = m_EyeSpec[side];
            spec.Art = art;
            return m_EyeMats[i] = FacePaint.Material(FacePaint.Eye(spec));
        }

        /// <summary>눈을 누른 만큼과 눈썹의 기울기·높이를 처음 놓은 자리에 더해 맞춘다.</summary>
        void PlaceFace()
        {
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var e = m_EyeAt[side];
                // 아래 눈꺼풀은 그 자리에 두고 위 눈꺼풀만 내려온 것처럼 (그림 속 눈 아래 끝은 가운데에서 반높이의 절반 아래)
                float y = e.Pos.y - (1f - m_FaceOpen) * e.Scale.y * 0.25f;
                e.T.localPosition = new Vector3(e.Pos.x, y, e.Pos.z + FaceZ(e.Pos.x, y) - FaceZ(e.Pos.x, e.Pos.y));
                e.T.localScale = new Vector3(e.Scale.x, e.Scale.y * m_FaceOpen, 1f);

                var b = m_BrowAt[side];
                y = b.Pos.y + m_FaceLift;
                b.T.localPosition = new Vector3(b.Pos.x, y, b.Pos.z + FaceZ(b.Pos.x, y) - FaceZ(b.Pos.x, b.Pos.y));
                b.T.localRotation = Quaternion.Euler(0, 180f + b.Yaw, 0) * Quaternion.Euler(0, 0, b.Roll - s * m_FaceTilt);
            }
        }

        static FacePart Mark(GameObject decal, float yaw, float roll)
            => new FacePart { T = decal.transform, Pos = decal.transform.localPosition, Scale = decal.transform.localScale, Yaw = yaw, Roll = roll };

        /// <summary>싸움에서 처음 쓰는 순간 멈칫하지 않도록, 출격하는 인형은 쓸 그림을 미리 그려 둔다 (같은 그림은 한 번만).</summary>
        void PrepareFace()
        {
            if (m_Owner == null || m_EyeR[0] == null) return;
            foreach (Mood m in s_RaidMoods)
            {
                var look = Expressions.Look(m);
                for (int side = 0; side < 2; side++) EyeMat(look.Eyes, side);
                FacePaint.Material(FacePaint.Mouth(m_MouthShape, look.Mouth, m_Lips));
            }
        }

        static readonly Mood[] s_RaidMoods = { Mood.Down, Mood.Pain, Mood.Treat, Mood.Reload, Mood.Focus, Mood.Weary };
    }
}

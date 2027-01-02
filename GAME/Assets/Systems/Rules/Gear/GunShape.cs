using System;
using System.Numerics;
using Dollcov.Core.Items;

namespace Dollcov.Core.Gear
{
    /// <summary>총의 생김새 갈래 (DollVisual.GunKind 와 차례가 같다).</summary>
    public enum GunForm { Pistol, MachinePistol, Smg, Carbine, Rifle, Dmr, Bolt, Shotgun, Lmg }

    /// <summary>
    /// 손에 든 총의 생김새. 원점은 오른손이 쥐는 손잡이 윗부분이고 +z 가 총구 쪽이다.
    /// 갈래마다 정한 자리(총구, 조준선, 두 손, 개머리 길이, 탄피 구멍)는 <see cref="Layout"/> 에 있고, 겉모습을 고쳐도 이 값은 바꾸지 않는다.
    /// 몸통은 GunShape.Bodies.cs, 부착물은 GunShape.Parts.cs, 움직임은 <see cref="GunMotion"/>.
    /// </summary>
    public sealed partial class GunShape
    {
        /// <summary>갈래마다 정해진 자리. 자세와 조준이 이 값에 걸려 있다.</summary>
        public readonly struct Layout
        {
            public readonly float MuzzleZ, MuzzleY, OpticY, OpticZ, StockLen;
            public readonly Vector3 GripL, Eject;
            public readonly int Casing;

            Layout(float muzzleZ, float muzzleY, float opticY, float opticZ, float stock, Vector3 gripL, Vector3 eject, int casing)
            {
                MuzzleZ = muzzleZ; MuzzleY = muzzleY; OpticY = opticY; OpticZ = opticZ; StockLen = stock; GripL = gripL; Eject = eject; Casing = casing;
            }

            public static Layout Of(GunForm f)
            {
                switch (f)
                {
                    case GunForm.Pistol: return new Layout(0.135f, 0.03f, 0.055f, 0.03f, 0f, new Vector3(-0.028f, -0.05f, -0.004f), new Vector3(0.018f, 0.045f, 0.04f), 0);
                    case GunForm.MachinePistol: return new Layout(0.165f, 0.03f, 0.055f, 0.03f, 0f, new Vector3(-0.028f, -0.05f, -0.004f), new Vector3(0.018f, 0.045f, 0.04f), 0);
                    case GunForm.Smg: return new Layout(0.39f, 0.035f, 0.062f, 0.06f, 0.22f, new Vector3(0, -0.01f, 0.21f), new Vector3(0.026f, 0.045f, 0.07f), 0);
                    case GunForm.Shotgun: return new Layout(0.6f, 0.054f, 0.068f, 0.06f, 0.24f, new Vector3(0, -0.016f, 0.29f), new Vector3(0.026f, 0.04f, 0.07f), 2);
                    case GunForm.Bolt: return new Layout(0.68f, 0.056f, 0.072f, 0.06f, 0.24f, new Vector3(0, -0.006f, 0.22f), new Vector3(0.02f, 0.06f, 0.06f), 1);
                    case GunForm.Lmg: return new Layout(0.64f, 0.038f, 0.089f, 0.05f, 0.22f, new Vector3(0, -0.008f, 0.25f), new Vector3(0.03f, 0.035f, 0.08f), 1);
                    case GunForm.Carbine: return new Layout(0.48f, 0.036f, 0.075f, 0.07f, 0.22f, new Vector3(0, -0.012f, 0.212f), new Vector3(0.026f, 0.045f, 0.07f), 1);
                    case GunForm.Dmr: return new Layout(0.66f, 0.036f, 0.075f, 0.07f, 0.22f, new Vector3(0, -0.009f, 0.245f), new Vector3(0.026f, 0.045f, 0.07f), 1);
                    default: return new Layout(0.57f, 0.036f, 0.075f, 0.07f, 0.22f, new Vector3(0, -0.012f, 0.233f), new Vector3(0.026f, 0.045f, 0.07f), 1);
                }
            }
        }

        /// <summary>성능으로 총 갈래를 고른다 (모드로 더한 총도 비슷한 모양이 된다).</summary>
        public static GunForm FormOf(ItemDefinition def)
        {
            var w = def.Weapon;
            if (w == null) return GunForm.Rifle;
            if (w.Pellets > 1) return GunForm.Shotgun;
            if (def.Width < 3) return w.Automatic ? GunForm.MachinePistol : GunForm.Pistol;
            if (w.MagazineSize >= 50) return GunForm.Lmg;
            if (!w.Automatic && w.FireInterval >= 0.9f) return GunForm.Bolt;
            if (!w.Automatic && def.Width >= 5) return GunForm.Dmr;
            if (def.Width <= 3) return w.Damage < 28f ? GunForm.Smg : GunForm.Carbine;
            return GunForm.Rifle;
        }

        public static bool IsLong(GunForm f) => f != GunForm.Pistol && f != GunForm.MachinePistol;

        public static readonly Vector3 GripR = new Vector3(0.03f, -0.032f, -0.014f);

        // ── 결과 ─────────────────────────────

        public readonly GearMesh Mesh;
        public readonly GunForm Form;
        public readonly Layout Place;
        /// <summary>움직이는 부분의 길이와 축.</summary>
        public readonly GunMotion Motion = new GunMotion();
        public bool Long => IsLong(Form);
        /// <summary>총구 끝 (부착물까지 더한 자리).</summary>
        public float MuzzleZ { get; private set; }
        /// <summary>조준선의 높이.</summary>
        public float SightY { get; private set; }
        /// <summary>레이저가 나오는 자리 (없으면 총구).</summary>
        public Vector3 Laser { get; private set; }
        public bool Suppressed { get; private set; }

        // ── 만드는 동안 쓰는 것 ─────────────────────────────

        readonly GearMesh g;
        readonly int m_Tier;          // 1 낡고 막 만든 것, 2 보통, 3 잘 다듬은 것
        readonly bool m_Battle;       // 나무를 쓴 큰 소총 (분류 RF)
        readonly bool m_Auto;         // 쏘면 저절로 다음 탄이 물리는가 (볼트액션과 펌프식은 아니다)
        readonly AttachmentStats m_Stock, m_Hand, m_Mag, m_Grip;
        readonly Finish Paint, PaintDark, Steel, Barrel, Bright, Poly, Rubber, Wood, Accent, Brass, Shell;
        static readonly Finish Dark = new Finish(0x0E0E10);
        static readonly Finish Seam = new Finish(0x17171A);

        /// <summary>fine 은 가까이서 볼 총 (주인공). 적이 든 총은 작은 것을 빼고 만든다.</summary>
        public static GunShape Build(ItemDefinition def, ItemInstance inst, bool fine) => new GunShape(def, inst, fine);

        GunShape(ItemDefinition def, ItemInstance inst, bool fine)
        {
            Form = FormOf(def);
            Place = Layout.Of(Form);
            Mesh = g = new GearMesh(fine);
            m_Tier = Math.Max(1, Math.Min(3, (int)def.Tier));
            m_Battle = Form == GunForm.Rifle && def.Weapon?.Class == WeaponClass.RF;
            m_Auto = Form != GunForm.Bolt && !(Form == GunForm.Shotgun && def.Weapon.FireInterval >= GunMotion.PumpInterval);
            g.Wear = m_Tier == 1 ? 0.8f : m_Tier == 2 ? 0.45f : 0.22f;
            m_Stock = inst?.GetAttachment(AttachmentSlot.Stock)?.Def.Attachment;
            m_Hand = inst?.GetAttachment(AttachmentSlot.Handguard)?.Def.Attachment;
            m_Mag = inst?.GetAttachment(AttachmentSlot.Magazine)?.Def.Attachment;
            m_Grip = inst?.GetAttachment(AttachmentSlot.Grip)?.Def.Attachment;

            // 총의 색은 칠한 총몸에, 나무를 쓰는 갈래는 나무에 입힌다. 쇠는 따뜻한 잿빛이라 총이 푸른 상자로 보이지 않는다
            var col = Finish.Hex(def.Color);
            bool wooden = m_Battle || Form == GunForm.Bolt || Form == GunForm.Shotgun;
            var gray = Finish.Hex(m_Tier == 1 ? 0x55534F : m_Tier == 2 ? 0x45454A : 0x3A3A40);
            Steel = new Finish(gray, 0.55f, 0.75f);
            Barrel = new Finish(Vector3.Lerp(gray, new Vector3(0.12f, 0.12f, 0.13f), 0.35f), 0.7f, 0.85f);
            Paint = wooden ? Steel : new Finish(Vector3.Lerp(col, gray, 0.5f), 0.35f, 0.45f);
            PaintDark = Paint.Shade(0.78f);
            Bright = new Finish(0x9C9A96, 0.9f, 1f);
            Poly = new Finish(wooden ? Finish.Hex(0x2C2B2A) : Vector3.Lerp(Finish.Hex(0x2B2B2D), col, 0.22f), 0.12f, 0f, 0f, 0.35f);
            Rubber = new Finish(0x1E1E1F, 0f, 0f, 0f, 1f);
            var w = m_Tier == 1 ? 0x8A5A34 : m_Tier == 2 ? 0x7A4A2A : 0x653822;
            Wood = new Finish(Vector3.Lerp(Finish.Hex(w), wooden ? col : Finish.Hex(w), 0.2f), m_Tier == 1 ? 0.1f : 0.45f, 0f, 1f);
            Accent = m_Tier == 3 ? new Finish(0xA9713A, 0.8f, 0.9f) : Steel;
            Brass = new Finish(0xC09545, 0.9f, 0.9f);
            Shell = new Finish(0xA8342C, 0.35f);

            MuzzleZ = Place.MuzzleZ;
            BuildBody();
            BuildAttachments(inst);
            g.Pop();
            g.Seal();
            Motion.Form = Form; Motion.Auto = m_Auto;
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        void BuildBody()
        {
            switch (Form)
            {
                case GunForm.Pistol:
                case GunForm.MachinePistol: PistolBody(); break;
                case GunForm.Smg: SmgBody(); break;
                case GunForm.Shotgun: ShotgunBody(); break;
                case GunForm.Bolt: BoltBody(); break;
                case GunForm.Lmg: LmgBody(); break;
                default: RifleBody(); break;
            }
            g.To(GearPart.Body);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Items;

namespace Dollcov.Core.Gear
{
    /// <summary>입은 장비가 붙는 관절.</summary>
    public enum WornJoint { Spine, Head, ArmL, ArmR, KneeL, KneeR, AnkleL, AnkleR }

    public enum PackKind
    {
        /// <summary>둥근 등가방: 덮개 하나와 버클 하나.</summary>
        Day,
        /// <summary>네모난 전술 배낭: 조임 끈 두 줄, 옆 주머니, 아래에 맨 깔개.</summary>
        Tactical,
        /// <summary>뼈대가 있는 큰 배낭: 위에도 깔개를 얹는다 (모드가 더한 큰 배낭).</summary>
        Expedition,
    }

    /// <summary>지금 몸에 걸친 장비의 겉모습만 추린 것. 같으면 모양도 같다.</summary>
    public struct WornSet : IEquatable<WornSet>
    {
        public bool HasPack;
        public PackKind Pack;
        public int PackW, PackH, PackColor;
        /// <summary>0 은 벗음, 1~3 은 등급.</summary>
        public int Vest, Helmet, Boots;
        public int VestColor, HelmetColor, BootsColor;

        public bool Any => HasPack || Vest > 0 || Helmet > 0 || Boots > 0;

        public static WornSet Of(ItemDefinition pack, ItemDefinition vest, ItemDefinition helmet, ItemDefinition boots)
        {
            var w = new WornSet();
            if (pack?.Backpack != null)
            {
                w.HasPack = true;
                w.PackW = pack.Backpack.GridWidth; w.PackH = pack.Backpack.GridHeight; w.PackColor = pack.Color;
                int area = w.PackW * w.PackH;
                w.Pack = area <= 20 ? PackKind.Day : area <= 35 ? PackKind.Tactical : PackKind.Expedition;
            }
            if (vest?.Armor != null && vest.Armor.Slot == ArmorSlot.Body)
            {
                w.Vest = vest.Armor.ArmorClass <= 2 ? 1 : vest.Armor.ArmorClass <= 4 ? 2 : 3;
                w.VestColor = vest.Color;
            }
            if (helmet?.Armor != null && helmet.Armor.Slot == ArmorSlot.Head)
            {
                w.Helmet = helmet.Armor.HeadDamageMul > 0.78f ? 1 : helmet.Armor.HeadDamageMul > 0.62f ? 2 : 3;
                w.HelmetColor = helmet.Color;
            }
            if (boots?.Armor != null && boots.Armor.Slot == ArmorSlot.Feet)
            {
                w.Boots = Math.Clamp((int)boots.Tier + 1 - (int)ItemTier.T1, 1, 3);
                w.BootsColor = boots.Color;
            }
            return w;
        }

        public bool Equals(WornSet o) => HasPack == o.HasPack && Pack == o.Pack && PackW == o.PackW && PackH == o.PackH && PackColor == o.PackColor
            && Vest == o.Vest && Helmet == o.Helmet && Boots == o.Boots && VestColor == o.VestColor && HelmetColor == o.HelmetColor && BootsColor == o.BootsColor;
        public override bool Equals(object o) => o is WornSet w && Equals(w);
        public override int GetHashCode() => HashCode.Combine(HasPack, PackW, PackH, PackColor, Vest, Helmet, Boots, VestColor);
    }

    /// <summary>
    /// 장비를 걸칠 몸의 치수 (모델 기준, 미터). 자작 캐릭터는 체형 수치에서, 완성형 외형은 그물을 재어 채운다.
    /// 몸통은 높이마다 옆 반지름과 앞·뒤로 나온 길이로 본다.
    /// </summary>
    public sealed class WornFit
    {
        /// <summary>기준 체형에서 몸통을 재는 높이. 실제 높이는 <see cref="T"/>.</summary>
        public static readonly float[] Rows = { 0.88f, 0.95f, 1.03f, 1.06f, 1.1f, 1.15f, 1.2f, 1.24f, 1.285f, 1.31f };
        public readonly float[] X = new float[Rows.Length], Front = new float[Rows.Length], Back = new float[Rows.Length];

        public float HipY = 0.78f, Height = 1f;
        public float T(float y) => HipY + (y - 0.78f) * Height;

        /// <summary>어깨 관절 자리 (옆, 위, 앞)와 위팔 굵기.</summary>
        public Vector3 Shoulder = new Vector3(0.19f, 1.26f, 0f);
        public float ArmR = 0.044f;

        /// <summary>윗몸·머리 관절의 높이. 몸통 모양은 윗몸 관절에서 잰 자리로 넘긴다.</summary>
        public float SpineY = 0.88f, HeadY = 1.47f;
        /// <summary>머리 관절 기준: 머리 덮개의 가운데와 배율 (1 이면 자작 캐릭터의 두상).</summary>
        public Vector3 HeadAt;
        public float HeadK = 1f;

        /// <summary>무릎에서 발목까지, 발목에서 바닥까지.</summary>
        public float Calf = 0.36f, AnkleH = 0.04f;
        /// <summary>정강이 굵기: 무릎 아래 0.25, 0.5, 0.75, 1 자리.</summary>
        public readonly float[] CalfR = { 0.051f, 0.046f, 0.035f, 0.03f };
        /// <summary>발: 반너비, 뒤, 앞, 발등 높이(발목 기준), 발목에서 옆으로 벗어난 거리(왼발 기준 바깥이 음수).</summary>
        public float FootW = 0.046f, FootBack = 0.083f, FootFront = 0.129f, FootTop = 0.05f, FootX;

        /// <summary>체형 수치로 채운다. 식은 DollVisual.Body.cs 의 몸통·다리와 같다.</summary>
        public static WornFit Custom(float hipY, float height, float width, float waist, float chest, Vector3 shoulder, float upperArm, float headY, float calf, float ankleH, float calfW, float foot)
        {
            var f = new WornFit
            {
                HipY = hipY, Height = height, Shoulder = shoulder, ArmR = 0.044f * upperArm * width, HeadY = headY, Calf = calf, AnkleH = ankleH,
                FootW = 0.046f * foot, FootBack = 0.05f * foot + MathF.Max(0.04f, 0.042f * foot) * 0.8f, FootFront = 0.1f * foot + 0.038f * foot * 0.8f,
            };
            f.SpineY = f.T(0.88f);
            float ws = MathF.Max(waist, 0.9f);
            float[] x = { 0.11f * ws, 0.102f * ws, 0.12f, 0.128f, 0.134f, 0.141f, 0.14f, 0.136f, 0.106f, 0.082f };
            float c = MathF.Max(chest, 0.85f);
            float[] z = { 0.083f, 0.081f, 0.093f, 0.099f * c, 0.103f * c, 0.103f * c, 0.095f * MathF.Max(1f, c), 0.084f, 0.068f, 0.056f };
            // 등에는 세일러 깃이 덧붙을 수 있다
            float[] b = { 0.083f, 0.079f, 0.088f, 0.093f, 0.099f, 0.109f, 0.113f, 0.111f, 0.084f, 0.062f };
            for (int i = 0; i < Rows.Length; i++) { f.X[i] = x[i] * width; f.Front[i] = z[i] * width; f.Back[i] = b[i] * width; }
            for (int i = 0; i < f.CalfR.Length; i++) f.CalfR[i] *= calfW * width;
            return f;
        }

        float Read(float[] a, float y)
        {
            int i = 1;
            while (i < Rows.Length - 1 && y > Rows[i]) i++;
            float t = Math.Clamp((y - Rows[i - 1]) / (Rows[i] - Rows[i - 1]), 0f, 1f);
            return a[i - 1] + (a[i] - a[i - 1]) * t;
        }

        public float XAt(float y) => Read(X, y);
        public float FrontAt(float y) => Read(Front, y);
        public float BackAt(float y) => Read(Back, y);

        /// <summary>몸통 겉면의 한 점. y 는 기준 높이, turn 은 앞에서 오른쪽으로 돌린 각도.</summary>
        public Vector3 On(float y, float turn, float lift)
        {
            float a = turn * MathF.PI / 180f, s = MathF.Sin(a), c = MathF.Cos(a);
            return new Vector3(s * (XAt(y) + lift), T(y), c * ((c >= 0f ? FrontAt(y) : BackAt(y)) + lift));
        }

        /// <summary>몸통 앞면(front) 또는 등에서 옆 자리가 x 인 점.</summary>
        public Vector3 Face(float y, float x, float lift, bool front)
        {
            float k = Math.Clamp(x / (XAt(y) + lift), -0.97f, 0.97f);
            float z = ((front ? FrontAt(y) : BackAt(y)) + lift) * MathF.Sqrt(1f - k * k);
            return new Vector3(x, T(y), front ? z : -z);
        }

        /// <summary>그 점에서 겉을 향한 쪽 (수평).</summary>
        public Vector3 Out(float y, Vector3 p)
        {
            float rx = XAt(y), rz = p.Z >= 0f ? FrontAt(y) : BackAt(y);
            return Vector3.Normalize(new Vector3(p.X / (rx * rx), 0f, p.Z / (rz * rz)));
        }

        /// <summary>어깨끈이 지나가는 옆 자리: 목과 어깨 끝 사이.</summary>
        public float StrapX => MathF.Min(XAt(1.2f) * 0.68f, MathF.Abs(Shoulder.X) * 0.56f);

        /// <summary>옆 자리 x 에서 어깨 윗면의 높이 (모델 기준).</summary>
        public float TopAt(float x)
        {
            float y = 1.31f;
            while (y > 1.2f && XAt(y) < x) y -= 0.004f;
            return T(y);
        }

        public float CalfAt(float k)
        {
            float s = Math.Clamp(k * 4f - 1f, 0f, 3f);
            int i = Math.Min((int)s, 2);
            return CalfR[i] + (CalfR[i + 1] - CalfR[i]) * (s - i);
        }
    }
}

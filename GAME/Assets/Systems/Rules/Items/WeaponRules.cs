using System;
using Dollcov.Core.Health;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 무기의 주무기·보조무기 성격, 부착물·총검 끼우기 규칙. 엔진과 떨어져 있어 규칙 검사로 시험할 수 있다.
    /// </summary>
    public static class WeaponRules
    {
        /// <summary>
        /// 총에 성격을 정하지 않았을 때(모드 총 등) 쓰는 기본값: 권총·기관단총은 보조무기, 나머지는 주무기.
        /// 기본 총 24종은 모두 총마다 직접 정해 둔다.
        /// </summary>
        public static WeaponRole DefaultRole(WeaponClass c)
            => c == WeaponClass.HG || c == WeaponClass.SMG ? WeaponRole.Secondary : WeaponRole.Primary;

        /// <summary>
        /// 이 물건이 이 총에 맞는 부착물인가 (다른 부착물과의 충돌은 보지 않는다): 자리·총기 분류·총검 자리.
        /// </summary>
        public static bool CanAttach(ItemDefinition gun, ItemDefinition att) => Fits(gun, att) == null;

        /// <summary>CanAttach 와 같고, 맞지 않으면 그 까닭을 돌려준다 (맞으면 null).</summary>
        public static string Fits(ItemDefinition gun, ItemDefinition att)
        {
            if (gun?.Weapon == null || att == null || att == gun) return "총이 아닙니다";
            var slot = att.AttachSlotOf;
            if (!slot.HasValue) return "부착물이 아닙니다";
            var st = att.Attachment;
            if (st?.Classes != null && st.Classes.Count > 0 && !st.Classes.Contains(gun.Weapon.Class))
                return WeaponClasses.Name(gun.Weapon.Class) + "에는 달 수 없습니다";
            if (att.AttachKindOf == AttachmentKind.Bayonet && !gun.Weapon.HasBayonetMount) return "총검 자리가 없는 총입니다";
            return null;
        }

        /// <summary>총열 덮개 없이 열린 부착물 1~4 자리 수.</summary>
        public static int BaseRails(ItemDefinition gun) => Math.Max(0, Math.Min(AttachmentSlots.RailMax, gun?.Weapon?.BaseRails ?? 1));

        /// <summary>총열 덮개(handguard, null 이면 없음)를 끼웠을 때 열리는 부착물 1~4 자리 수.</summary>
        public static int RailCount(ItemDefinition gun, ItemDefinition handguard)
        {
            int n = BaseRails(gun);
            var hs = handguard?.Attachment;
            if (hs != null && hs.RailSlots > 0) n = Math.Max(n, Math.Min(AttachmentSlots.RailMax, hs.RailSlots));
            return n;
        }

        /// <summary>지금 열린 부착물 1~4 자리 수.</summary>
        public static int RailCount(ItemInstance gun) => RailCount(gun?.Def, gun?.GetAttachment(AttachmentSlot.Handguard)?.Def);

        /// <summary>부착물 1~4 자리가 지금 열려 있는가.</summary>
        public static bool RailOpen(ItemInstance gun, AttachmentSlot s)
            => AttachmentSlots.IsRail(s) && (int)s - (int)AttachmentSlot.Rail1 < RailCount(gun);

        /// <summary>
        /// 서로 함께 달 수 없는 부착물 종류. 같은 자리에 들어가 저절로 갈리는 것(아래 자리의 손잡이·양각대·하부 무기·총검)은 적지 않는다.
        /// </summary>
        static readonly (AttachmentKind a, AttachmentKind b, string why)[] s_Conflicts =
        {
            (AttachmentKind.ShortBarrel, AttachmentKind.GrenadeLauncher, "총열이 짧아 하부 유탄발사기를 달 수 없습니다"),
            (AttachmentKind.ShortBarrel, AttachmentKind.UnderShotgun, "총열이 짧아 하부 산탄총을 달 수 없습니다"),
            (AttachmentKind.ShortBarrel, AttachmentKind.Bayonet, "총열이 짧아 총검을 달 수 없습니다"),
            (AttachmentKind.ShortBarrel, AttachmentKind.Bipod, "총열이 짧아 양각대를 달 수 없습니다"),
        };

        /// <summary>두 종류가 함께 달릴 수 없으면 그 까닭 (되면 null).</summary>
        public static string ConflictOf(AttachmentKind a, AttachmentKind b)
        {
            if (a == AttachmentKind.None || b == AttachmentKind.None) return null;
            foreach (var c in s_Conflicts)
                if ((c.a == a && c.b == b) || (c.a == b && c.b == a)) return c.why;
            return null;
        }

        /// <summary>
        /// 부착물을 총의 이 자리에 붙일 수 있는지 본다. 그 자리에 있던 것은 바뀐다고 보고 셈에서 뺀다.
        /// 되면 null, 안 되면 까닭.
        /// </summary>
        public static string CheckAt(ItemInstance gun, ItemInstance att, AttachmentSlot slot)
        {
            if (gun == null || att == null || att == gun) return "총이 아닙니다";
            string why = Fits(gun.Def, att.Def);
            if (why != null) return why;
            var want = att.Def.AttachSlotOf.Value;
            var kind = att.Def.AttachKindOf;
            var st = att.Def.Attachment;
            if (want == AttachmentSlot.Rail1)
            {
                if (!AttachmentSlots.IsRail(slot)) return "부착물 1~4 자리에 다는 물건입니다";
                if ((att.Def.RailMountsOf & AttachmentSlots.MountOf(slot)) == 0)
                    return AttachmentSlots.MountNames(att.Def.RailMountsOf) + " 자리에만 달 수 있습니다";
                if (!RailOpen(gun, slot)) return AttachmentSlots.Name(slot) + " 자리가 닫혀 있습니다 (총열 덮개로 엽니다)";
            }
            else if (slot != want) return AttachmentSlots.Name(want) + " 자리에 다는 물건입니다";

            // 총열 덮개를 바꾸면 닫히는 자리에 달린 부착물이 없어야 한다
            if (slot == AttachmentSlot.Handguard)
            {
                int open = RailCount(gun.Def, att.Def);
                for (int i = open; i < AttachmentSlots.RailMax; i++)
                {
                    var r = gun.GetAttachment(AttachmentSlot.Rail1 + i);
                    if (r != null) return "이 총열 덮개는 부착물 자리가 " + open + "개라 " + AttachmentSlots.Name(AttachmentSlot.Rail1 + i) + "의 " + r.Def.ShortName + "을(를) 먼저 떼야 합니다";
                }
            }

            bool blocksTop = st != null && st.BlocksTop;
            for (int i = 0; i < AttachmentSlots.Count; i++)
            {
                var s = (AttachmentSlot)i;
                if (s == slot) continue;
                var other = gun.GetAttachment(s);
                if (other == null || other == att) continue;
                var ok = other.Def.AttachKindOf;
                if (AttachmentSlots.IsRail(slot) && AttachmentSlots.IsRail(s) && ok == kind && kind != AttachmentKind.None)
                    return "같은 종류 부착물(" + other.Def.ShortName + ")이 이미 달려 있습니다";
                string c = ConflictOf(kind, ok);
                if (c != null) return c + " (" + other.Def.ShortName + ")";
                var os = other.Def.Attachment;
                if (os != null && os.BlocksTop && slot == AttachmentSlot.Rail4) return other.Def.ShortName + "이(가) 위 자리를 가립니다";
                if (blocksTop && s == AttachmentSlot.Rail4) return "위 자리의 " + other.Def.ShortName + "을(를) 먼저 떼야 합니다 (" + att.Def.ShortName + "이(가) 위 자리를 가림)";
            }
            return null;
        }

        /// <summary>
        /// 부착물을 붙일 자리를 고른다. 정해진 자리가 있는 부착물은 그 자리, 부착물 1~4에 붙는 것은
        /// 빈 자리 → 같은 종류가 있는 자리 → 바꿀 수 있는 첫 자리 순으로 고른다. 붙일 곳이 없으면 null 과 까닭.
        /// </summary>
        public static AttachmentSlot? FindSlot(ItemInstance gun, ItemInstance att, out string why)
        {
            why = gun == null || att == null ? "총이 아닙니다" : Fits(gun.Def, att.Def);
            if (why != null) return null;
            var want = att.Def.AttachSlotOf.Value;
            if (want != AttachmentSlot.Rail1)
            {
                why = CheckAt(gun, att, want);
                return why == null ? want : (AttachmentSlot?)null;
            }
            string first = null;
            AttachmentSlot? same = null, any = null;
            for (int i = 0; i < AttachmentSlots.RailMax; i++)
            {
                var s = AttachmentSlot.Rail1 + i;
                string w = CheckAt(gun, att, s);
                if (w != null) { first = first ?? w; continue; }
                var cur = gun.GetAttachment(s);
                if (cur == null) { why = null; return s; }
                if (same == null && cur.Def.AttachKindOf == att.Def.AttachKindOf) same = s;
                if (any == null) any = s;
            }
            if (same.HasValue || any.HasValue) { why = null; return same ?? any; }
            why = first ?? "달 자리가 없습니다";
            return null;
        }

        /// <summary>바꾸지 않고 빈 자리에 붙일 수 있으면 그 자리 (없으면 null).</summary>
        public static AttachmentSlot? FreeSlot(ItemInstance gun, ItemInstance att)
        {
            var s = FindSlot(gun, att, out _);
            return s.HasValue && gun.GetAttachment(s.Value) == null ? s : null;
        }

        /// <summary>이 자리의 부착물을 뗄 수 있는가 (총열 덮개를 떼면 닫히는 자리에 부착물이 있으면 안 된다). 되면 null.</summary>
        public static string CheckDetach(ItemInstance gun, AttachmentSlot slot)
        {
            if (gun?.GetAttachment(slot) == null) return "달린 부착물이 없습니다";
            if (slot != AttachmentSlot.Handguard) return null;
            int open = RailCount(gun.Def, null);
            for (int i = open; i < AttachmentSlots.RailMax; i++)
            {
                var r = gun.GetAttachment(AttachmentSlot.Rail1 + i);
                if (r != null) return AttachmentSlots.Name(AttachmentSlot.Rail1 + i) + "의 " + r.Def.ShortName + "을(를) 먼저 떼야 합니다";
            }
            return null;
        }

        /// <summary>총에 달린 총검 (부착물 1~4 가운데 근접 무기). 없으면 null.</summary>
        public static ItemInstance BayonetOf(ItemInstance gun)
        {
            if (gun?.Attachments == null) return null;
            for (int i = 0; i < AttachmentSlots.RailMax; i++)
            {
                var r = gun.GetAttachment(AttachmentSlot.Rail1 + i);
                if (r?.Def.Melee != null) return r;
            }
            return null;
        }

        /// <summary>총에 달린 하부 무기(유탄발사기·산탄총). 없으면 null.</summary>
        public static ItemInstance UnderOf(ItemInstance gun)
        {
            if (gun?.Attachments == null) return null;
            for (int i = 0; i < AttachmentSlots.RailMax; i++)
            {
                var r = gun.GetAttachment(AttachmentSlot.Rail1 + i);
                if (r?.Def.Attachment?.Under != null) return r;
            }
            return null;
        }

        // ── 명중 ──────────────────────────────
        /// <summary>명중률 0일 때 퍼짐(도).</summary>
        public const float SpreadAtZero = 20f;
        /// <summary>명중률이 이만큼 오르면 퍼짐이 절반이 된다.</summary>
        public const float HalvingPoints = 15f;

        /// <summary>명중률로 퍼짐(도)을 계산한다. 15점마다 퍼짐이 절반 (같은 점수는 어느 총에서나 같은 비율로 듣는다).</summary>
        public static float SpreadOf(float accuracy) => SpreadAtZero * (float)Math.Pow(0.5, Clamp(accuracy, -30f, 150f) / HalvingPoints);

        /// <summary>퍼짐(도)을 명중률로 바꾼다 (SpreadOf 의 반대).</summary>
        public static float AccuracyOf(float spreadDeg) => spreadDeg <= 0f ? 150f : HalvingPoints * (float)(Math.Log(SpreadAtZero / spreadDeg) / Math.Log(2));

        /// <summary>최종 명중률 = 명중률 × (1 + 명중보정/100). 명중보정은 더해서 쓴다 (+10% 둘이면 +20%). 0 아래로는 내려가지 않는다.</summary>
        public static float FinalAccuracy(float points, float bonusPercent)
            => Math.Max(0f, points) * Math.Max(0f, 1f + bonusPercent / 100f);

        // ── 정조준 (1인칭) ─────────────────────
        /// <summary>부착물의 조준 배율. 배율을 적지 않은 배율 조준경(예전 모드)은 4배.</summary>
        public static float ZoomOf(AttachmentStats st)
            => st == null ? 1f : st.Zoom > 1f ? Math.Min(st.Zoom, 32f) : st.Kind == AttachmentKind.Scope ? 4f : 1f;

        /// <summary>
        /// 다 겨눴을 때 퍼짐 배율. 1인칭에서는 조준점에 맞아야 하므로 크게 줄고, 배율이 높을수록 더 준다 (1배 0.3, 4배 약 0.21, 16배 0.15).
        /// 산탄은 흩어지는 것이 성질이라 0.6.
        /// </summary>
        public static float AimSpreadMul(WeaponStats w)
            => w == null || w.Pellets > 1 ? 0.6f : 0.3f / (float)Math.Pow(Math.Max(1f, w.Zoom), 0.25);

        /// <summary>1배율일 때 세로 시야각이 baseFov(도)이면 zoom 배로 확대했을 때의 시야각.</summary>
        public static float ZoomedFov(float baseFov, float zoom)
            => (float)(2.0 * Math.Atan(Math.Tan(baseFov * Math.PI / 360.0) / Math.Max(1f, zoom)) * 180.0 / Math.PI);

        // ── 무게 ──────────────────────────────
        /// <summary>무게가 이 값일 때 손맛이 예전 기본값(정조준 0.25초, 조준 중 이동 65%, 움직이며 퍼짐 1.7배)과 같다.</summary>
        public const float ReferenceWeight = 3.5f;

        /// <summary>
        /// 총과 부착물을 합친 무게로 손맛을 정한다. 무거울수록 정조준이 느리고, 정조준 중 느리게 걷고, 움직이며 쏘면 더 퍼진다.
        /// aimTimeMul 은 부착물들의 정조준 시간 배율을 곱한 값.
        /// </summary>
        public static void ApplyWeight(WeaponStats w, float totalWeight, float aimTimeMul)
        {
            w.TotalWeight = totalWeight;
            float d = totalWeight - ReferenceWeight;
            w.AimTime = Clamp((0.25f + 0.045f * d) * aimTimeMul, 0.08f, 1.2f);
            w.AimMoveMul = Clamp(0.65f - 0.03f * d, 0.35f, 0.85f);
            w.MoveSpreadMax = Clamp(1.7f + 0.07f * d, 1.3f, 2.6f);
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>한 번의 근접 공격: 무엇으로, 얼마나 세게, 어디까지 닿는지.</summary>
    public sealed class MeleeAttack
    {
        /// <summary>휘두르는 근접 무기 물건 (총검이면 총에 붙은 근접 무기).</summary>
        public ItemInstance Weapon;
        public MeleeStats Stats;
        /// <summary>실제로 닿는 거리 (총검이면 근접 무기 사거리 + 총검 추가 거리).</summary>
        public float Range;
        /// <summary>총에 붙은 총검으로 찌른다.</summary>
        public bool Bayonet;
        /// <summary>손에 들지 않고 근접 무기 칸(3번)에서 바로 꺼내 휘두른다.</summary>
        public bool Quick;
        public float Damage => Stats.Damage;
        public float Interval => Stats.AttackInterval;
    }

    /// <summary>
    /// 근접 공격 규칙.
    /// - 근접 무기를 손에 들면 사격 버튼이나 근접 공격 키로 휘두른다.
    /// - 총검을 단 총을 들고 근접 공격 키를 누르면 총검으로 찌른다 (피해는 그 근접 무기와 같고 사거리만 BayonetReach 만큼 길다).
    /// - 근접 무기 칸(3번)에 보조무기인 근접 무기가 있으면 손에 들지 않아도 근접 공격 키로 바로 휘두른다.
    ///   주무기 근접 무기는 손에 들어야만 휘두른다.
    /// </summary>
    public static class MeleeLogic
    {
        /// <summary>총검으로 찌를 때 근접 무기 사거리에 더하는 거리(미터).</summary>
        public const float BayonetReach = 0.55f;

        /// <summary>근접 공격 키로 바로 휘두를 수 있는 근접 무기 칸 물건인가 (보조무기 근접 무기).</summary>
        public static bool IsQuickMelee(ItemDefinition def)
            => def?.Melee != null && def.Melee.Role == WeaponRole.Secondary;

        /// <summary>손에 든 물건으로 하는 근접 공격 (근접 무기 또는 총검 단 총). 없으면 null.</summary>
        public static MeleeAttack ForHeld(ItemInstance held)
        {
            if (held == null) return null;
            var m = held.Def.Melee;
            if (m != null) return new MeleeAttack { Weapon = held, Stats = m, Range = m.Range };
            if (held.Def.Weapon != null)
            {
                var b = WeaponRules.BayonetOf(held);
                var bm = b?.Def.Melee;
                if (bm != null) return new MeleeAttack { Weapon = b, Stats = bm, Range = bm.Range + BayonetReach, Bayonet = true };
            }
            return null;
        }

        /// <summary>
        /// 근접 공격 키를 눌렀을 때 하는 공격. 손에 든 것(근접 무기·총검) 먼저, 없으면 근접 무기 칸(3번)의 보조무기 근접 무기.
        /// 아무것도 없으면 null.
        /// </summary>
        public static MeleeAttack ForKey(ItemInstance held, ItemInstance meleeSlot)
        {
            var a = ForHeld(held);
            if (a != null) return a;
            if (meleeSlot != null && IsQuickMelee(meleeSlot.Def))
                return new MeleeAttack { Weapon = meleeSlot, Stats = meleeSlot.Def.Melee, Range = meleeSlot.Def.Melee.Range, Quick = true };
            return null;
        }

        /// <summary>근접 공격 키로 공격할 수 있는가.</summary>
        public static bool CanUseKey(ItemInstance held, ItemInstance meleeSlot) => ForKey(held, meleeSlot) != null;

        /// <summary>
        /// 맞힌 뒤 근접 무기의 덧붙은 효과 (칼의 출혈, 둔기의 골절). 피해 계산(HealthModel.ApplyDamage) 뒤에 부른다.
        /// roll01 은 0~1 난수. 일으킨 효과를 결과에 적는다.
        /// </summary>
        public static void ApplyEffects(HealthModel health, BodyPartType part, MeleeStats m, Func<float> roll01, ref DamageResult r)
        {
            if (health == null || m == null || health.IsDead) return;
            var p = health[part];
            if (m.BleedChance > 0f && p.Bleeding == BleedLevel.None && roll01() < m.BleedChance)
            {
                p.Bleeding = BleedLevel.Light;
                r.CausedBleeding = true;
            }
            if (m.FractureChance > 0f && p.IsLimb && !p.Fractured && roll01() < m.FractureChance)
            {
                p.Fractured = true;
                r.CausedFracture = true;
            }
        }

        /// <summary>근접 무기가 맞히는 부위를 0~1 난수로 고른다 (몸통을 가장 많이, 머리는 드물게).</summary>
        public static BodyPartType PickPart(float roll)
        {
            if (roll < 0.08f) return BodyPartType.Head;
            if (roll < 0.40f) return BodyPartType.Chest;
            if (roll < 0.60f) return BodyPartType.Stomach;
            if (roll < 0.70f) return BodyPartType.LeftArm;
            if (roll < 0.80f) return BodyPartType.RightArm;
            if (roll < 0.90f) return BodyPartType.LeftLeg;
            return BodyPartType.RightLeg;
        }
    }
}

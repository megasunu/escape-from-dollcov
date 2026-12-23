using System;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 실제로 존재하는 물건 하나(또는 한 묶음).
    /// </summary>
    public sealed class ItemInstance
    {
        static int s_NextUid = 1;

        public int Uid;
        public ItemDefinition Def;
        public int Count = 1;
        /// <summary>방어구 내구도, 의료품 남은 치료량.</summary>
        public float Durability;
        /// <summary>무기에 장전된 탄 수.</summary>
        public int LoadedAmmo;
        /// <summary>장전된 탄 종류. null이면 총의 기본 탄.</summary>
        public string LoadedAmmoId;
        /// <summary>보험에 들었는지.</summary>
        public bool Insured;
        string m_EffectiveAmmo;
        /// <summary>총의 열 (0~100, 과열). 저장하지 않는다. 지금 열은 GunHeat.Current 로 읽는다 (쏘지 않으면 식는다).</summary>
        public float Heat;
        /// <summary>Heat 를 마지막으로 잰 시각(초).</summary>
        public double HeatAt;
        /// <summary>남은 사용 횟수 (횟수 방식 의료품).</summary>
        public int UsesLeft;

        public int X;
        public int Y;
        public bool Rotated;

        /// <summary>배낭일 때 들어 있는 내용물.</summary>
        public GridInventory Contents;

        /// <summary>무기에 붙은 부착물 (부착 칸 번호별).</summary>
        public ItemInstance[] Attachments;
        WeaponStats m_Effective;
        int m_EffectiveVersion = -1;
        int m_AttachVersion;
        /// <summary>부착물이 바뀔 때마다 늘어난다 (겉모습 갱신용).</summary>
        public int AttachVersion => m_AttachVersion;

        /// <summary>
        /// 부착물·탄·무게를 반영한 실제 무기 성능. 무기가 아니면 null.
        /// 부착물을 붙이고 떼거나 탄 종류를 바꾸면 다시 계산한다.
        /// </summary>
        public WeaponStats Weapon
        {
            get
            {
                if (Def.Weapon == null) return null;
                string ammoId = LoadedAmmoId ?? Def.Weapon.AmmoId;
                if (m_EffectiveVersion != m_AttachVersion || m_Effective == null || m_EffectiveAmmo != ammoId)
                {
                    // 기본 탄도 성능 배율을 가질 수 있으므로 늘 반영한다
                    var ammo = ItemDatabase.Get(ammoId)?.Ammo;
                    var b = Def.Weapon;
                    var w = new WeaponStats
                    {
                        Class = b.Class, Role = b.Role, BayonetMount = b.BayonetMount, Damage = b.Damage, FireInterval = b.FireInterval, MagazineSize = b.MagazineSize, ReloadTime = b.ReloadTime,
                        Spread = b.Spread, Range = b.Range, Automatic = b.Automatic, Pellets = b.Pellets,
                        Penetration = b.Penetration, NoiseRadius = b.NoiseRadius, AmmoId = b.AmmoId, BaseRails = b.BaseRails,
                        Accuracy = b.Accuracy, HeatPerShot = b.HeatPerShot, HeatMul = b.HeatMul,
                    };
                    // 명중률(고정)과 명중보정(%): 총열·조준경은 점수를, 손잡이·개머리판·조준경 등은 %를 더한다
                    float points = b.Accuracy > 0f ? b.Accuracy : WeaponRules.AccuracyOf(b.Spread);
                    float bonus = 0f, spreadMul = 1f;
                    if (ammo != null)
                    {
                        w.Damage *= ammo.DamageMul;
                        if (ammo.Penetration >= 0f) w.Penetration = ammo.Penetration;
                        w.Penetration = Math.Max(0f, Math.Min(1f, w.Penetration + ammo.PenetrationAdd));
                        points += ammo.AccuracyFlat;
                        w.HeatMul *= ammo.HeatMul;
                        w.Tracer = ammo.Tracer;
                        if (ammo.Pellets > 0) w.Pellets = ammo.Pellets;
                        spreadMul *= ammo.SpreadMul;
                    }
                    float aimMul = 1f;
                    if (Attachments != null)
                    foreach (var a in Attachments)
                    {
                        var st = a?.Def.Attachment;
                        if (st == null) continue;
                        points += st.AccuracyFlat;
                        bonus += st.AccuracyBonus;
                        spreadMul *= st.SpreadMul;
                        w.HeatMul *= st.HeatMul;
                        w.NoiseRadius *= st.NoiseMul;
                        w.Damage *= st.DamageMul;
                        w.Range *= st.RangeMul;
                        w.MagazineSize = Math.Max(1, (int)Math.Round(w.MagazineSize * st.MagazineMul));
                        w.ReloadTime *= st.ReloadMul;
                        w.RecoilMul *= st.RecoilMul;
                        w.HipSpreadMul *= st.HipSpreadMul;
                        w.VisibilityMul *= st.VisibilityMul;
                        w.FlashMul *= st.FlashMul;
                        w.Zoom = Math.Max(w.Zoom, WeaponRules.ZoomOf(st));
                        if (w.Pellets > 1) { w.PelletSpreadH *= st.PelletSpreadH; w.PelletSpreadV *= st.PelletSpreadV; }
                        aimMul *= st.AimTimeMul;
                        if (st.Kind == AttachmentKind.Bipod)
                        {
                            w.HasBipod = true;
                            w.BipodSpreadMul *= st.BipodSpreadMul;
                            w.BipodRecoilMul *= st.BipodRecoilMul;
                        }
                        if (st.Light) w.HasLight = true;
                        if (st.Laser) w.HasLaser = true;
                    }
                    WeaponRules.ApplyWeight(w, Weight, aimMul);
                    w.AccuracyPoints = points;
                    w.AccuracyBonus = bonus;
                    w.FinalAccuracy = WeaponRules.FinalAccuracy(points, bonus);
                    w.Spread = WeaponRules.SpreadOf(w.FinalAccuracy) * spreadMul;
                    w.AmmoId = ammoId;
                    m_Effective = w;
                    m_EffectiveVersion = m_AttachVersion;
                    m_EffectiveAmmo = ammoId;
                }
                return m_Effective;
            }
        }

        public ItemInstance GetAttachment(AttachmentSlot slot)
        {
            int i = (int)slot;
            return Attachments != null && i >= 0 && i < Attachments.Length ? Attachments[i] : null;
        }

        /// <summary>이 부착물이 달린 자리. 달려 있지 않으면 null.</summary>
        public AttachmentSlot? SlotOfAttachment(ItemInstance att)
        {
            if (Attachments == null || att == null) return null;
            for (int i = 0; i < Attachments.Length; i++) if (Attachments[i] == att) return (AttachmentSlot)i;
            return null;
        }

        /// <summary>
        /// 이 물건을 이 총에 끼울 수 있는가 (부착물, 또는 총검 자리가 있는 총에 총검이 되는 근접 무기).
        /// 자리·위치·충돌 규칙을 모두 본다 (WeaponRules.FindSlot).
        /// </summary>
        public bool CanAttach(ItemInstance att) => att != null && att != this && WeaponRules.FindSlot(this, att, out _) != null;

        /// <summary>끼울 수 없는 까닭 (끼울 수 있으면 null).</summary>
        public string AttachProblem(ItemInstance att)
        {
            WeaponRules.FindSlot(this, att, out string why);
            return why;
        }

        /// <summary>부착물(또는 총검)을 알맞은 자리에 붙인다. 원래 그 자리에 붙어 있던 것을 돌려준다.</summary>
        public ItemInstance Attach(ItemInstance att)
        {
            var slot = WeaponRules.FindSlot(this, att, out string why);
            if (!slot.HasValue) throw new InvalidOperationException("부착할 수 없습니다: " + why);
            return Put(att, slot.Value);
        }

        /// <summary>부착물을 정한 자리에 붙인다. 원래 붙어 있던 것을 돌려준다.</summary>
        public ItemInstance AttachAt(ItemInstance att, AttachmentSlot slot)
        {
            string why = WeaponRules.CheckAt(this, att, slot);
            if (why != null) throw new InvalidOperationException("부착할 수 없습니다: " + why);
            return Put(att, slot);
        }

        ItemInstance Put(ItemInstance att, AttachmentSlot slot)
        {
            if (Attachments == null || Attachments.Length < AttachmentSlots.Count)
            {
                var grown = new ItemInstance[AttachmentSlots.Count];
                if (Attachments != null) Array.Copy(Attachments, grown, Attachments.Length);
                Attachments = grown;
            }
            int i = (int)slot;
            var old = Attachments[i];
            att.Owner?.Remove(att);
            Attachments[i] = att;
            m_AttachVersion++;
            ClampAmmo();
            Owner?.MarkChanged();
            return old;
        }

        /// <summary>
        /// 부착물을 뗀다. 총열 덮개를 떼면 닫히는 자리에 부착물이 남아 있으면 떼지 않고 null (WeaponRules.CheckDetach).
        /// </summary>
        public ItemInstance Detach(AttachmentSlot slot)
        {
            if (Attachments == null || (int)slot >= Attachments.Length) return null;
            if (WeaponRules.CheckDetach(this, slot) != null) return null;
            var old = Attachments[(int)slot];
            Attachments[(int)slot] = null;
            m_AttachVersion++;
            ClampAmmo();
            Owner?.MarkChanged();
            return old;
        }

        /// <summary>탄창이 작아졌으면 넘치는 탄 수를 돌려준다 (ClampAmmo 후 확인용).</summary>
        public int OverflowAmmo;

        /// <summary>부착물을 원래대로 되돌렸을 때, 넘쳐 빠졌던 탄을 탄창에 다시 넣는다.</summary>
        public void RestoreOverflow()
        {
            var w = Weapon;
            if (w == null || OverflowAmmo <= 0) return;
            int n = Math.Min(OverflowAmmo, Math.Max(0, w.MagazineSize - LoadedAmmo));
            LoadedAmmo += n;
            OverflowAmmo -= n;
        }

        void ClampAmmo()
        {
            var w = Weapon;
            if (w != null && LoadedAmmo > w.MagazineSize)
            {
                OverflowAmmo += LoadedAmmo - w.MagazineSize;
                LoadedAmmo = w.MagazineSize;
            }
        }

        /// <summary>지금 들어 있는 격자. 없으면 null.</summary>
        public GridInventory Owner;

        public int Width => Rotated ? Def.Height : Def.Width;
        public int Height => Rotated ? Def.Width : Def.Height;

        public ItemInstance(ItemDefinition def, int count = 1)
        {
            Def = def ?? throw new ArgumentNullException(nameof(def));
            Uid = s_NextUid++;
            Count = Math.Max(1, Math.Min(count, def.MaxStack));
            if (def.Armor != null) Durability = def.Armor.MaxDurability;
            if (def.Weapon != null) Durability = Repair.GunMax;
            if (def.Medical != null)
            {
                Durability = def.Medical.HealPool;
                UsesLeft = def.Medical.Uses;
            }
            if (def.Backpack != null)
                Contents = new GridInventory(def.Backpack.GridWidth, def.Backpack.GridHeight, def.Name);
        }

        /// <summary>불러오기 시 저장된 고유 번호를 쓰고, 이후 번호가 겹치지 않게 한다.</summary>
        public static void ReserveUid(int uid)
        {
            if (uid >= s_NextUid) s_NextUid = uid + 1;
        }

        /// <summary>현재 가치 (개수, 내구도 반영).</summary>
        public int Value
        {
            get
            {
                float v = Def.BasePrice * Count;
                if (Def.Armor != null && Def.Armor.MaxDurability > 0)
                    v *= 0.3f + 0.7f * (Durability / Def.Armor.MaxDurability);
                if (Def.Weapon != null) v *= 0.4f + 0.6f * Math.Min(1f, Durability / Repair.GunMax);
                if (Def.Medical != null)
                {
                    if (Def.Medical.HealPool > 0) v *= Math.Max(0.1f, Durability / Def.Medical.HealPool);
                    else if (Def.Medical.Uses > 1) v *= Math.Max(0.1f, UsesLeft / (float)Def.Medical.Uses);
                }
                int total = (int)v;
                if (Attachments != null)
                    foreach (var a in Attachments) if (a != null) total += a.Value;
                if (Contents != null)
                    foreach (var it in Contents.Items) total += it.Value;
                return total;
            }
        }

        /// <summary>내용물·부착물까지 합친 무게(킬로그램).</summary>
        public float Weight
        {
            get
            {
                float w = Def.Weight * Count;
                if (Attachments != null)
                    foreach (var a in Attachments) if (a != null) w += a.Weight;
                if (Contents != null)
                    foreach (var it in Contents.Items) w += it.Weight;
                return w;
            }
        }

        /// <summary>이 물건 안에 다른 물건이 (중첩 포함) 들어 있는지.</summary>
        public bool ContainsGrid(GridInventory grid)
        {
            if (Contents == null) return false;
            if (Contents == grid) return true;
            foreach (var it in Contents.Items)
                if (it.ContainsGrid(grid)) return true;
            return false;
        }

        public ItemInstance SplitOff(int amount)
        {
            if (amount <= 0 || amount >= Count) return null;
            Count -= amount;
            return new ItemInstance(Def, amount);
        }
    }
}

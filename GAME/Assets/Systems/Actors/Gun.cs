using System;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손에 든 총의 상태(연사 간격, 재장전). 플레이어와 적이 함께 쓴다.
    /// </summary>
    public sealed class Gun
    {
        public readonly ItemInstance Item;
        readonly WeaponStats m_Fixed;
        /// <summary>쏘는 성능. 하부 무기면 부착물에 적힌 둘째 총의 성능 (탄은 부착물 물건에 들어간다).</summary>
        public WeaponStats Stats => m_Fixed ?? Item.Weapon;
        /// <summary>하부 무기(유탄발사기·산탄총)인가.</summary>
        public bool IsUnder => m_Fixed != null;
        /// <summary>지금 열 0~100 (하부 무기는 0).</summary>
        public float Heat => IsUnder ? 0f : GunHeat.Current(Item, Time.timeAsDouble);
        /// <summary>열 때문에 넓어지는 퍼짐 배율.</summary>
        public float HeatSpreadMul => IsUnder ? 1f : GunHeat.SpreadMul(Heat, Stats.FinalAccuracy);
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(1f - (m_ReloadEnd - Time.time) / Stats.ReloadTime) : 0f;

        float m_NextShot;
        float m_ReloadEnd;
        Func<int, int> m_TakeAmmo;
        bool m_TriggerReleased = true;

        public Gun(ItemInstance item)
        {
            Item = item;
        }

        /// <summary>하부 무기: 부착물 물건(탄이 들어가는 곳)과 그 부착물의 둘째 총 성능.</summary>
        public Gun(ItemInstance attachment, WeaponStats under)
        {
            Item = attachment;
            m_Fixed = under;
        }

        public bool CanFire => !IsReloading && Time.time >= m_NextShot && Item.LoadedAmmo > 0;

        /// <summary>방아쇠 처리. 발사했으면 true. held: 누르고 있음, pressed: 이번 프레임에 눌렀음.</summary>
        /// <summary>고장 나서 쏠 수 없는 상태.</summary>
        public bool Jammed;

        /// <summary>고장을 손본다 (잠깐 쏠 수 없다).</summary>
        public void ClearJam()
        {
            if (!Jammed) return;
            Jammed = false;
            m_NextShot = Time.time + 1.1f;
        }

        public bool Trigger(bool held, bool pressed, out bool clicked)
        {
            clicked = false;
            if (!held) { m_TriggerReleased = true; return false; }
            if (!Stats.Automatic && !m_TriggerReleased && !pressed) return false;
            if (IsReloading || Time.time < m_NextShot) return false;
            m_TriggerReleased = false;
            if (Jammed)
            {
                if (pressed) clicked = true;
                m_NextShot = Time.time + 0.25f;
                return false;
            }
            if (Item.LoadedAmmo <= 0)
            {
                if (pressed) clicked = true;
                m_NextShot = Time.time + 0.25f;
                return false;
            }
            Item.LoadedAmmo--;
            m_NextShot = FireClock.Next(m_NextShot, Time.time, Time.deltaTime, Stats.FireInterval);
            if (!IsUnder) GunHeat.Shot(Item, Time.timeAsDouble); // 쏠수록 달아오른다
            return true;
        }

        /// <summary>재장전 시작. takeAmmo(필요량) → 실제로 꺼낸 양.</summary>
        public bool StartReload(Func<int, int> takeAmmo, int available)
        {
            if (IsReloading || Item.LoadedAmmo >= Stats.MagazineSize || available <= 0) return false;
            IsReloading = true;
            m_ReloadEnd = Time.time + Stats.ReloadTime;
            m_TakeAmmo = takeAmmo;
            return true;
        }

        public void CancelReload()
        {
            IsReloading = false;
            m_TakeAmmo = null;
        }

        /// <summary>매 프레임 호출. 재장전이 끝난 프레임에 true.</summary>
        public bool Tick()
        {
            if (!IsReloading || Time.time < m_ReloadEnd) return false;
            IsReloading = false;
            int need = Stats.MagazineSize - Item.LoadedAmmo;
            int got = m_TakeAmmo != null ? m_TakeAmmo(need) : need;
            Item.LoadedAmmo += got;
            m_TakeAmmo = null;
            return true;
        }
    }

    public struct ShotHit
    {
        public Actor Victim;
        public bool Killed;
        public bool Headshot;
        public Vector3 Point;
        public float Damage;
        public bool Armored;
    }

    /// <summary>총알 판정. 즉시 맞는 방식(광선 판정)을 쓴다.</summary>
    public static class Ballistics
    {
        static readonly RaycastHit[] s_Hits = new RaycastHit[128];

        /// <summary>
        /// origin에서 aimPoint 방향으로 쏜다. spreadMul로 탄 퍼짐을 조절한다.
        /// 맞힌 대상 목록을 onHit으로 알려 준다. showFrom 을 주면 궤적을 그 자리(1인칭 총구)에서 그린다.
        /// </summary>
        public static void Fire(Actor shooter, Vector3 origin, Vector3 aimPoint, WeaponStats s, float spreadMul,
            float damageMul, Color tracer, Action<ShotHit> onHit, Vector3? showFrom = null)
        {
            // 예광탄: 빛나는 궤적이 쏜 자리를 드러낸다
            if (s.Tracer && shooter != null) Noise.Expose(shooter.transform.position, Noise.TracerExposeRadius, shooter);
            Vector3 baseDir = aimPoint - origin;
            if (baseDir.sqrMagnitude < 0.0001f) baseDir = shooter.transform.forward;
            baseDir.Normalize();

            for (int p = 0; p < s.Pellets; p++)
            {
                float spread = s.Spread * spreadMul;
                var dir = Quaternion.AngleAxis(UnityEngine.Random.Range(-spread, spread) * s.PelletSpreadH, Vector3.up)
                          * Quaternion.AngleAxis(UnityEngine.Random.Range(-spread, spread) * 0.35f * s.PelletSpreadV, Vector3.Cross(baseDir, Vector3.up))
                          * baseDir;

                int n = Physics.RaycastNonAlloc(origin, dir, s_Hits, s.Range, Layers.ShotMask, QueryTriggerInteraction.Collide);
                Array.Sort(s_Hits, 0, n, HitDistanceComparer.Instance);

                Vector3 end = origin + dir * s.Range;
                for (int i = 0; i < n; i++)
                {
                    var h = s_Hits[i];
                    var hb = h.collider.GetComponent<Hitbox>();
                    if (hb != null)
                    {
                        if (hb.Owner == shooter || hb.Owner == null || hb.Owner.IsDead) continue;
                        // 아군 사격 방지 (협동 모드 대비)
                        if (hb.Owner.Team == shooter.Team) continue;
                        end = h.point;
                        // 멀어질수록 위력 감소
                        float falloff = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(h.distance / s.Range));
                        var r = hb.Owner.TakeHit(hb.Part, s.Damage * damageMul * falloff, s.Penetration, shooter, h.point, dir);
                        onHit?.Invoke(new ShotHit { Victim = hb.Owner, Killed = r.Killed, Headshot = hb.Part == Core.Health.BodyPartType.Head,
                            Point = h.point, Damage = r.Dealt, Armored = r.ArmorAbsorbed > 0f });
                        break;
                    }
                    if (h.collider.isTrigger || SeatOfNext(i, n)) continue;
                    end = h.point;
                    Fx.ImpactSurface(h.point, h.normal, dir, SurfaceColor(h.collider), true, h.collider);
                    Sfx.Impact(h.point, h.normal, h.collider);
                    break;
                }
                if (s.Tracer) Fx.Shot(showFrom ?? origin, end, new Color(1f, 0.45f, 0.2f, 1f), true); // 예광탄: 밝고 긴 궤적
                else Fx.Shot(showFrom ?? origin, end, tracer);
                if (p == 0) Sfx.NearMiss(shooter, origin, end);
            }
        }

        /// <summary>i 번째로 닿은 것이, 바로 뒤에 맞을 이가 앉아 있는 의자인지.</summary>
        static bool SeatOfNext(int i, int n)
        {
            for (int k = i + 1; k < n && s_Hits[k].distance < s_Hits[i].distance + 1f; k++)
            {
                var hb = s_Hits[k].collider.GetComponent<Hitbox>();
                if (hb != null && hb.Owner != null && !hb.Owner.IsDead && hb.Owner.SitsOn == s_Hits[i].collider) return true;
                if (hb == null && !s_Hits[k].collider.isTrigger) return false;
            }
            return false;
        }

        /// <summary>맞은 면의 색 (먼지·파편 색). 그물이 따로 있는 합친 지형은 기본 흙빛.</summary>
        static Color SurfaceColor(Collider c)
        {
            var r = c.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color")) return r.sharedMaterial.color;
            if (r == null && c.TryGetComponent<SurfaceTag>(out var tag) && tag.Tint.HasValue) return tag.Tint.Value;
            return new Color(0.6f, 0.56f, 0.5f);
        }

        sealed class HitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        /// <summary>두 점 사이에 벽 같은 장애물이 없는지 (판정 충돌체는 무시).</summary>
        public static bool ClearLine(Vector3 a, Vector3 b)
            => !Physics.Linecast(a, b, Layers.ShotMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>총소리 같은 소음을 적에게 알린다.</summary>
    public static class Noise
    {
        /// <summary>자리, 들리는 거리, 낸 사람, 자리를 잘못 짐작하는 정도의 배율.</summary>
        public static event Action<Vector3, float, Actor, float> Emitted;

        public static void Emit(Vector3 pos, float radius, Actor source, float guessErrorMul = 1f) => Emitted?.Invoke(pos, radius, source, guessErrorMul);

        /// <summary>쏜 자리가 정확히 드러났다 (예광탄의 빛나는 궤적). 소리와 달리 자리 오차가 없다.</summary>
        public static event Action<Vector3, float, Actor> Exposed;

        /// <summary>예광탄 궤적이 보이는 거리.</summary>
        public const float TracerExposeRadius = 70f;

        public static void Expose(Vector3 pos, float radius, Actor source) => Exposed?.Invoke(pos, radius, source);

        public static void ClearListeners() { Emitted = null; Exposed = null; }
    }
}

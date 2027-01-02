using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처의 하루: 저장된 시각과 날씨로 빛을 맞추고, 움직이는 것을 짓고, 동료에게 때에 맞는 일을 시킨다.
    /// 시각은 저장된 그대로라 은신처에 있는 동안 흐르지 않는다 (출격을 마치면 바뀐다).
    /// </summary>
    public partial class HideoutWalk
    {
        HideoutSky m_Sky;
        HideoutLife m_Life;
        /// <summary>벽과 마당의 움직이는 것 (가구와 시설의 것은 그 위에 더한다).</summary>
        HideoutStir m_ShellStir;
        /// <summary>제 방을 나와 작업 마당에 있는 동료들.</summary>
        readonly HashSet<string> m_OnDuty = new HashSet<string>();
        /// <summary>개발용: 저장된 값 대신 쓸 시각과 날씨, 모두 제 방에 있게 할지.</summary>
        static float? s_TestHour;
        static Weather? s_TestWeather;
        bool m_AllHome;

        float Hour => s_TestHour ?? P.WorldHour;
        DayPart Part => m_AllHome ? DayPart.Any : CompanionDay.PartOf(Hour);

        /// <summary>개발용: 은신처의 시각이나 날씨를 바꾸고 지금 층을 다시 짓는다 (선 자리는 그대로, 저장은 바뀌지 않는다).</summary>
        public void TestSky(float? hour, Weather? weather)
        {
            m_AllHome = false;
            if (hour != null) s_TestHour = hour;
            if (weather != null) s_TestWeather = weather;
            var at = m_Walker.transform.position;
            float yaw = m_Walker.transform.eulerAngles.y;
            var f = m_Cam.FlatForward;
            GoTo(m_Floor, null);
            m_Walker.Teleport(at, yaw);
            m_Cam.SnapTo(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
        }

        /// <summary>개발용: 지금 때에 맞는 일을 하는 동료의 앞에 선다 (index 번째, 잠·차·이야기·일). 방해하지 않을 만큼 떨어진다.</summary>
        void TestDayLife(int index)
        {
            m_AllHome = false;
            GoTo(Floor.Ground, null);
            var can = m_Residents.FindAll(r => r.Roam != null && r.Roam.Act != RoamAct.None);
            if (can.Count == 0) return;
            var who = can[index % can.Count];
            var s = who.Roam.ActStop;
            Vector3 at;
            float yaw;
            if (who.Room != null)
            {
                at = new Vector3(who.Room.DoorX, 0.05f, who.Room.DoorZ + who.Room.Inward * 0.8f);
                yaw = who.Room.North ? 0f : 180f;
            }
            else
            {
                float side = s.AtZ > 0f ? 1f : -1f;
                at = new Vector3(Mathf.Clamp(s.AtX, m_Plan.HallX0 + 1f, m_Plan.HallX1 - 1f), 0.05f, Mathf.Clamp(s.AtZ - side * 4f, -2f, 2f));
                yaw = side > 0f ? 0f : 180f;
            }
            m_Walker.Teleport(at, yaw);
            m_Cam.SnapTo(yaw);
        }

        void ReadSky()
        {
            m_Sky = new HideoutSky(Hour, s_TestWeather ?? HideoutSky.WeatherOf(P.Stats.Raids));
            m_OnDuty.Clear();
            if (m_AllHome) return;
            foreach (var c in CompanionDatabase.All)
            {
                if (m_OnDuty.Count >= CompanionDay.MostInHall) break;
                if (CompanionLogic.IsJoined(P, c.Id) && DwellingLogic.RoomOfCompanion(P, c.Id) != null && CompanionDay.OnDuty(Part, c.Id, P.Stats.Raids, HideoutLogic.LevelOf(P, c.Station)))
                    m_OnDuty.Add(c.Id);
            }
        }

        static Color Paint(Tint t) => new Color(t.R, t.G, t.B);

        void ApplyLight()
        {
            var sun = m_Flow.Sun;
            m_Sky.Room(m_Floor, out float pitch, out float yaw, out var color, out float power, out float shadow, out var ambient);
            sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = shadow;
            sun.color = Paint(color);
            sun.intensity = power;
            // 밤의 방은 등불이 고루 비추므로 그림자를 높은 화질에서만 드리운다 (출격 지역의 밤과 같다). 그만큼 그리기가 줄어든다
            SceneLighting.SetShadowRange(40f, m_Floor != Floor.Basement && DayClock.IsNight(Hour) ? 2 : 0);
            RenderSettings.fog = false;
            var amb = Paint(ambient);
            // 위는 밝고 아래는 어두운 세 방향 주변광: 점 조명 없이도 입체감이 난다
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = amb * 1.25f + new Color(0.02f, 0.02f, 0.05f);
            RenderSettings.ambientEquatorColor = amb * new Color(1.05f, 0.95f, 0.85f);
            RenderSettings.ambientGroundColor = amb * 0.45f;
            m_Cam.Camera.backgroundColor = m_Floor == Floor.Basement ? new Color(0.03f, 0.03f, 0.04f) : Lit(Paint(m_Sky.Haze), sun, pitch);
        }

        /// <summary>마당 끝의 빛깔이 빛을 받은 모습: 배경과 마당의 이음매가 드러나지 않게 한다.</summary>
        static Color Lit(Color c, Light sun, float pitch)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color L(Color k) => linear ? k.linear : k;
            var light = L(sun.color * sun.intensity) * Mathf.Sin(pitch * Mathf.Deg2Rad) + L(RenderSettings.ambientSkyColor);
            var o = L(c) * light;
            o = linear ? o.gamma : o;
            o.a = 1f;
            return o;
        }

        /// <summary>움직이는 것을 담을 그물을 새로 연다. 벽과 마당의 것은 층을 지을 때 한 번만 담는다.</summary>
        HideoutStir NewStir() => new HideoutStir(Hour, Time.timeSinceLevelLoad);

        /// <summary>벽과 마당, 시설, 지금 놓인 가구의 움직이는 것을 모아 한 그물로 단다.</summary>
        void RefreshLife()
        {
            if (m_Life == null || m_ShellStir == null) return;
            var s = m_ShellStir.Copy();
            foreach (var sp in m_Plan.Stations)
                s.Station(sp.Type, HideoutLogic.LevelOf(P, sp.Type), new HideoutStir.Stand(sp.X, sp.Z, 0f, sp.North ? -1f : 1f, 2f, 1.2f));
            foreach (var r in m_Plan.Rooms)
            {
                if (!DwellingLogic.IsRestored(P, r.Room) || !P.RoomItems.TryGetValue(r.Room.Id, out var grid)) continue;
                foreach (var it in grid.Items)
                {
                    if (it.Def == null || it == m_Carry) continue;
                    HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float x, out float z);
                    FurnitureMove.Facing(r, x, it.Rotated, out float fx, out float fz);
                    s.Furniture(it.Def, new HideoutStir.Stand(x, z, fx, fz, it.Width * HideoutLayout.Cell, it.Height * HideoutLayout.Cell));
                }
            }
            m_Life.Show(s);
        }

        // ── 동료의 하루 ─────────────────────────

        /// <summary>때를 알려 주고, 이미 그 일을 하고 있게 한다.</summary>
        void StartDay()
        {
            foreach (var r in m_Residents)
            {
                if (r.Roam == null) continue;
                r.Roam.SetPart(Part);
                r.Roam.Settle(m_Roamers);
                Place(r);
            }
        }

        /// <summary>규칙이 정한 일의 정도를 몸짓으로 옮긴다.</summary>
        void ShowDay(Resident r)
        {
            var k = r.Roam;
            var s = k.ActStop;
            r.Visual.SetLying(k.LieWeight, new Vector3(s.PillowX, 0f, s.PillowZ), new Vector3(s.HeadX, 0f, s.HeadZ), 0.47f);
            r.Visual.SetRepose(k.DozeWeight, k.LeanWeight, k.TeaWeight);
            r.Visual.SetTalking(k.TalkWeight, k.Saying);
        }
    }
}

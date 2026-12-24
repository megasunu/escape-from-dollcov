using Dollcov.Core.Loot;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>고정 지도 설계도를 짧게 적기 위한 도구.</summary>
    static class PlanKit
    {
        internal static PlanDoor[] At(params PlanDoor[] doors) => doors;

        /// <summary>같은 물건을 여러 자리에 놓는다 (x, z 를 번갈아 적는다).</summary>
        internal static void Put(MapPlan m, PlanProp kind, float yaw, params float[] xz)
        {
            for (int i = 0; i + 1 < xz.Length; i += 2) m.Items.Add(new PlanItem(kind, xz[i], xz[i + 1], yaw));
        }

        internal static void Crate(MapPlan m, ContainerKind kind, float x, float z, float yaw, float chance = 0.85f, float richness = 1f)
            => m.Crates.Add(new PlanCrate(kind, x, z, yaw, chance, richness));

        internal static PlanExit Exit(MapPlan m, string id, string name, float x, float z)
        {
            var e = new PlanExit { Id = id, Name = name, At = new PlanPoint(x, z) };
            m.Exits.Add(e);
            return e;
        }

        internal static void Spawn(MapPlan m, float x, float z, params string[] exits)
            => m.Spawns.Add(new PlanSpawn { At = new PlanPoint(x, z), OpenExits = exits });
    }
}

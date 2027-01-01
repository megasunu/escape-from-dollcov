using System;
using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Profile
{
    /// <summary>출격에서 돌아오지 못했을 때 잃는 것.</summary>
    public static class RaidLoss
    {
        /// <summary>가져간 장비를 잃고, 보험에 든 것을 돌려받는다 (보험 물건 수, 돌려받은 수).</summary>
        public static (int total, int back) LoseGear(PlayerProfile p, Random rng, IList<Trader> traders)
        {
            var insured = Insurance.InsuredCarried(p.Loadout);
            p.Loadout.LoseOnDeath();
            var back = Insurance.ResolveDeath(p, insured, rng, it => Trader.BestBuyer(traders, it).SellPriceOf(it));
            return (insured.Count, back.Count);
        }

        /// <summary>출격 중에 게임을 껐을 때: 쓰러졌을 때와 똑같이 셈한다. held 는 임시 대원으로 나갔을 때 맡긴 원래 장비.</summary>
        public static void Quit(PlayerProfile p, OperatorRun.Held held, Random rng, IList<Trader> traders)
        {
            // 보험에 든 장비는 쓰러졌을 때와 똑같이 돌려받는다
            if (held == null) LoseGear(p, rng, traders);
            p.Stats.Raids++;
            p.Stats.Deaths++;
            if (held != null) OperatorRun.Finish(p, held, false, traders.Count > 0 ? traders[0] : null);
            p.GrantReliefIfBroke(); // 다음에 켰을 때 빈손으로 남지 않게
        }
    }
}

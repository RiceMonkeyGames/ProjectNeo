using NUnit.Framework;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Flow;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// SIEGE-28: Game 씬은 1등급(성벽 1층, 보루·망루 잠김)으로 시작한다. 높은 성벽·보루·망루를 쓰는 시험이 방어 시설을 실제
    /// 업그레이드 경로로 그 등급까지 올리게 돕는다. 업그레이드 비용은 시험 골드에서 빼지 않는다(전후 골드가 같다).
    /// 등급 한도와 망루 높이는 다음 프레임을 기다리지 않고 바로 성에 맞춘다.
    /// </summary>
    internal static class CastleTierTestSupport
    {
        /// <summary>보루가 열리는 등급(레벨 1 = 2등급).</summary>
        public const int Bastions = 1;
        /// <summary>성벽 2층과 성가퀴가 열리는 등급(레벨 2 = 3등급).</summary>
        public const int TwoStoreys = 2;
        /// <summary>성벽 3층이 열리는 등급(레벨 4 = 5등급).</summary>
        public const int ThreeStoreys = 4;

        /// <summary>방어 시설을 <paramref name="level"/>(0부터)까지 올리고 성에 바로 적용한다. 이미 그 위면 그대로 둔다.</summary>
        public static FacilityState Raise(int level)
        {
            var facilities = Object.FindAnyObjectByType<GameFacilities>();
            Assert.IsNotNull(facilities, "Game facilities are missing.");
            FacilityState defense = facilities.Facility(FacilityType.Defense);
            Assert.IsNotNull(defense, "The run has no Defense facility.");
            Assert.IsTrue(CastleTierRules.IsTiered(defense.Definition), "Run ProjectNeo/Setup/Castle Wall Tiers (SIEGE-28).");
            Wallet wallet = Object.FindAnyObjectByType<GameBattleController>().RunLink.State.Wallet;
            int gold = wallet.Gold;
            while (defense.Level < level && !defense.IsMaxLevel)
            {
                wallet.AddGold(defense.NextUpgradeCost.gold);
                Assert.IsTrue(defense.TryUpgrade(wallet), "Defense upgrade failed.");
            }
            if (wallet.Gold > gold) wallet.TrySpend(new Cost(wallet.Gold - gold));
            ConstructionWorld world = Object.FindAnyObjectByType<ConstructionWorld>();
            world.SetTierLimits(CastleTierRules.LimitsOf(defense.Definition, defense.Level));
            world.GrowTowers();
            return defense;
        }
    }
}

using System.Collections.Generic;
using System.Text;
using ProjectNeo.Walls;

namespace ProjectNeo.Facilities
{
    /// <summary>
    /// 성벽 등급 규칙(SIEGE-28, 사용자 결정 2026-11-30). 방어 시설 레벨이 곧 성벽 등급이고(레벨 0 = 1등급), 그 레벨의
    /// <see cref="CastleTier"/> 값이 성벽·보루 최대 층, 망루 높이, 보루 해금, 성벽·보루 체력 배율을 정한다.
    /// 씬을 알지 않는다. 화면 문구(툴팁)도 여기서 만든다.
    /// </summary>
    public static class CastleTierRules
    {
        /// <summary>
        /// 저장 기록의 성벽 등급 버전. 0은 등급 전 저장이라 지은 것에 맞춰 등급을 다시 정한다(<see cref="RequiredLevel"/>).
        /// </summary>
        public const int SaveVersion = 1;

        const string Up = "<color=#9FE1CB>", End = "</color>";

        /// <summary>등급 표가 있는 방어 시설인지. 모든 레벨에 등급 값이 있어야 한다.</summary>
        public static bool IsTiered(FacilityDefinition defense)
        {
            if (defense == null || defense.Type != FacilityType.Defense || defense.Levels.Count == 0) return false;
            foreach (FacilityLevel level in defense.Levels) if (!level.castleTier.HasValues) return false;
            return true;
        }

        /// <summary>그 레벨(0부터)의 건설 한도. 등급 표가 없으면 <see cref="CastleTierLimits.None"/>.</summary>
        public static CastleTierLimits LimitsOf(FacilityDefinition defense, int level)
        {
            if (!IsTiered(defense)) return CastleTierLimits.None;
            CastleTier tier = defense.Levels[Clamp(level, defense.Levels.Count)].castleTier;
            return new CastleTierLimits(tier.wallStoreyCap, tier.towerStoreys, tier.bastionsUnlocked, tier.wallHealthPercent);
        }

        /// <summary>
        /// 이미 지은 것을 모두 허락하는 가장 낮은 레벨(0부터). 등급 전 저장을 불러올 때 쓴다(아무것도 없애지 않는다).
        /// <paramref name="wallStoreys"/>는 가장 높은 성벽·보루 층, <paramref name="towerStoreys"/>는 가장 높은 망루 층(없으면 0),
        /// <paramref name="battlements"/>는 지금 성가퀴 모양(그보다 약한 모양의 등급으로 내리지 않는다).
        /// 모두 허락하는 레벨이 없으면 마지막 레벨.
        /// </summary>
        public static int RequiredLevel(FacilityDefinition defense, int wallStoreys, int towerStoreys, bool hasBastion,
            BattlementStyle battlements)
        {
            if (!IsTiered(defense)) return 0;
            IReadOnlyList<FacilityLevel> levels = defense.Levels;
            for (int i = 0; i < levels.Count; i++)
            {
                CastleTier tier = levels[i].castleTier;
                if (tier.wallStoreyCap < wallStoreys) continue;
                if (towerStoreys > 0 && tier.towerStoreys < towerStoreys) continue;
                if (hasBastion && !tier.bastionsUnlocked) continue;
                if (levels[i].battlementStyle < battlements) continue;
                return i;
            }
            return levels.Count - 1;
        }

        /// <summary>
        /// 등급 버튼 툴팁(사용자 결정 2026-11-30, A안): 지금 → 다음 등급의 성벽 최대 층, 망루 높이, 성벽·보루 체력, 새로 열리는 것과
        /// <paramref name="costLine"/>(골드·작업 시간). 최고 등급이면 지금 값과 최고 등급이라는 말.
        /// </summary>
        public static string Describe(FacilityDefinition defense, int level, string costLine)
        {
            if (!IsTiered(defense)) return string.Empty;
            int count = defense.Levels.Count;
            level = Clamp(level, count);
            FacilityLevel now = defense.Levels[level];
            var text = new StringBuilder();
            if (level >= count - 1)
            {
                text.Append($"성벽 {level + 1}등급 (최고 등급)");
                text.Append("\n성벽 최대 ").Append(Storeys(now.castleTier.wallStoreyCap));
                text.Append("\n망루 ").Append(Tower(now.castleTier.towerStoreys));
                text.Append($"\n성벽·보루 HP {Percent(now.castleTier)}%");
                text.Append("\n흉벽: ").Append(Battlement(now.battlementStyle));
                return text.ToString();
            }
            FacilityLevel next = defense.Levels[level + 1];
            CastleTier a = now.castleTier, b = next.castleTier;
            text.Append($"성벽 {level + 1}등급 → {level + 2}등급");
            text.Append("\n성벽 최대 ").Append(Change(Storeys(a.wallStoreyCap), Storeys(b.wallStoreyCap)));
            text.Append("\n망루 ").Append(Change(Tower(a.towerStoreys), Tower(b.towerStoreys)));
            text.Append("\n성벽·보루 HP ").Append(Change(Percent(a) + "%", Percent(b) + "%"));
            List<string> unlocks = Unlocks(now, next);
            if (unlocks.Count > 0) text.Append("\n해금: ").Append(Up).Append(string.Join(", ", unlocks)).Append(End);
            if (!string.IsNullOrEmpty(costLine)) text.Append('\n').Append(costLine);
            return text.ToString();
        }

        /// <summary>그 레벨에서 다음 레벨로 오를 때 새로 열리는 것(망루, 보루, 더 높은 성벽·망루, 성가퀴).</summary>
        public static List<string> Unlocks(FacilityLevel now, FacilityLevel next)
        {
            var list = new List<string>();
            CastleTier a = now.castleTier, b = next.castleTier;
            if (a.towerStoreys <= 0 && b.towerStoreys > 0) list.Add("망루");
            if (!a.bastionsUnlocked && b.bastionsUnlocked) list.Add("보루");
            if (b.wallStoreyCap > a.wallStoreyCap) list.Add($"성벽 {b.wallStoreyCap}층");
            if (a.towerStoreys > 0 && b.towerStoreys > a.towerStoreys) list.Add($"망루 {b.towerStoreys}층");
            if (next.battlementStyle > now.battlementStyle) list.Add(Battlement(next.battlementStyle));
            return list;
        }

        static string Change(string from, string to) => from == to ? from + " (그대로)" : $"{from} → {Up}{to}{End}";
        static string Storeys(int storeys) => storeys + "층";
        static string Tower(int storeys) => storeys > 0 ? storeys + "층" : "지을 수 없음";
        static int Percent(CastleTier tier) => tier.wallHealthPercent > 0 ? tier.wallHealthPercent : 100;

        static string Battlement(BattlementStyle style) => style switch
        {
            BattlementStyle.Parapet => "낮은 흉벽",
            BattlementStyle.Crenellated => "성가퀴",
            _ => "없음",
        };

        static int Clamp(int level, int count) => level < 0 ? 0 : level >= count ? count - 1 : level;
    }
}

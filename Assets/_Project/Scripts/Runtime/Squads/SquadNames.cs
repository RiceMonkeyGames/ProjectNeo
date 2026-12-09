using ProjectNeo.Combat;

namespace ProjectNeo.Squads
{
    /// <summary>부대 표시 이름. 준비·전투 HUD와 공성 배치 안내가 함께 쓴다.</summary>
    public static class SquadNames
    {
        /// <summary>"1번 부대 · 근접"처럼 번호와 종류를 붙인 이름. 종류는 부대원의 공격 방식에서 읽는다.</summary>
        public static string Of(SquadCommandCenter center, int squad)
        {
            string name = "부대 " + (squad + 1);
            if (center == null || squad < 0 || squad >= center.Squads.Count) return name;
            bool melee = false, ranged = false;
            foreach (UnitCombatAI member in center.Squads[squad].Members)
            {
                if (member == null || member.Actor == null || member.Actor.Profile == null) continue;
                if (member.Actor.Profile.AttackKind == AttackKind.Projectile) ranged = true;
                else melee = true;
            }
            if (melee && ranged) return name + " - 혼성";
            return melee ? name + " - 근접" : ranged ? name + " - 궁수" : name;
        }
    }
}

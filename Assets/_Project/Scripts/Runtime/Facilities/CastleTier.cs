using System;

namespace ProjectNeo.Facilities
{
    /// <summary>
    /// 방어 시설 한 레벨의 성벽 등급 값(SIEGE-28). 방어 시설 레벨이 곧 성벽 등급이고, 레벨 목록이 등급 표다.
    /// 성벽 최대 층이 0이면 등급 값이 없는 레벨로 보고 등급 규칙을 쓰지 않는다(예전 데이터).
    /// </summary>
    [Serializable]
    public struct CastleTier
    {
        /// <summary>성벽·보루를 쌓을 수 있는 가장 높은 층(1부터). 0이면 등급 값 없음.</summary>
        public int wallStoreyCap;
        /// <summary>모든 망루의 층 수. 0이면 망루를 지을 수 없다.</summary>
        public int towerStoreys;
        public bool bastionsUnlocked;
        /// <summary>성벽·보루 최대 체력 배율(%). 0이면 100으로 본다.</summary>
        public int wallHealthPercent;

        public bool HasValues => wallStoreyCap > 0;

        public static CastleTier Create(int wallStoreyCap, int towerStoreys, bool bastionsUnlocked, int wallHealthPercent) =>
            new CastleTier
            {
                wallStoreyCap = wallStoreyCap, towerStoreys = towerStoreys,
                bastionsUnlocked = bastionsUnlocked, wallHealthPercent = wallHealthPercent,
            };
    }
}

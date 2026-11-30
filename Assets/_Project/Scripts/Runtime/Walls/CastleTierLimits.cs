namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성벽 등급이 건설에 거는 한도(SIEGE-28). <see cref="ConstructionWorld"/>가 배치 검사·망루 높이·체력에 쓴다.
    /// <see cref="Active"/>가 거짓이면(기본값) 등급 규칙이 없다: 예전처럼 조각 정의의 층 제한과 망루 처음 층 수만 따른다.
    /// </summary>
    public readonly struct CastleTierLimits
    {
        /// <summary>등급 규칙을 쓰는지. 거짓이면 아래 값을 보지 않는다.</summary>
        public readonly bool Active;
        /// <summary>성벽·보루를 쌓을 수 있는 가장 높은 층(1부터).</summary>
        public readonly int WallStoreyCap;
        /// <summary>모든 망루의 층 수. 0이면 망루를 지을 수 없다.</summary>
        public readonly int TowerStoreys;
        public readonly bool BastionsUnlocked;
        /// <summary>성벽·보루 최대 체력 배율(%, 100이 기본).</summary>
        public readonly int WallHealthPercent;

        public CastleTierLimits(int wallStoreyCap, int towerStoreys, bool bastionsUnlocked, int wallHealthPercent)
        {
            Active = true;
            WallStoreyCap = wallStoreyCap < 1 ? 1 : wallStoreyCap;
            TowerStoreys = towerStoreys < 0 ? 0 : towerStoreys;
            BastionsUnlocked = bastionsUnlocked;
            WallHealthPercent = wallHealthPercent < 1 ? 100 : wallHealthPercent;
        }

        public static CastleTierLimits None => default;

        public bool TowersUnlocked => !Active || TowerStoreys > 0;

        /// <summary>그 조각 종류의 최대 체력 배율. 성벽·보루만 등급을 따른다(망루·성문·계단은 1).</summary>
        public float HealthScale(BuildPieceKind kind) =>
            Active && (kind == BuildPieceKind.Wall || kind == BuildPieceKind.Bastion) ? WallHealthPercent / 100f : 1f;

        public bool Equals(CastleTierLimits other) =>
            Active == other.Active && WallStoreyCap == other.WallStoreyCap && TowerStoreys == other.TowerStoreys
            && BastionsUnlocked == other.BastionsUnlocked && WallHealthPercent == other.WallHealthPercent;
    }
}

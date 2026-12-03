namespace ProjectNeo.Run
{
    public sealed partial class RunState
    {
        /// <summary>스테이지 보스 고르기에 쓰는 시드(CONTENT-02). 런 시드에서만 나오므로 저장된 시드로 이어 하면 같은 보스가 나온다.</summary>
        public int BossSeedFor(int stageNumber) => unchecked(Seed * 668265263 + stageNumber * 374761393 + 1013904223);

        /// <summary>
        /// 이 런에서 해당 스테이지가 두 번째 보스 후보를 쓰는지(CONTENT-02). 후보가 하나인 스테이지는 이 값을 무시한다.
        /// </summary>
        public bool UsesAlternateBoss(int stageNumber) =>
            Stages.BossRules.PicksAlternate(new Core.SeededRandom(BossSeedFor(stageNumber)));
    }
}

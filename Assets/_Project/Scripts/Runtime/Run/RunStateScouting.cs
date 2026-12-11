namespace ProjectNeo.Run
{
    /// <summary>
    /// 정찰(PREP-07, Q-53). 준비 시간을 들여 다음 전투의 숨긴 적 무리를 모두 공개한다. 숨긴 무리가 있는지는 적 정보(EnemyIntel)가
    /// 알고 있으므로 바깥에서 넘겨받는다. 정찰한 준비 번호는 런 저장에 남아, 이어하기 뒤에도 공개된 채로 보인다.
    /// </summary>
    public sealed partial class RunState
    {
        /// <summary>정찰한 준비 번호(그때의 <see cref="BattlesFought"/>). 아직 없으면 -1.</summary>
        public int ScoutedPreparation { get; private set; } = -1;

        /// <summary>이번 준비(와 그 전투)에서 이미 정찰했는가. 다음 준비가 시작되면 다시 false다.</summary>
        public bool ScoutedThisPreparation => ScoutedPreparation >= 0 && ScoutedPreparation == BattlesFought;

        /// <summary>정찰 한 번에 드는 준비 시간. 시간 설정이 없으면 0.</summary>
        public float ScoutHours => PrepTime != null ? PrepTime.ScoutHours : 0f;

        /// <summary>지금 정찰할 수 있는지 돌려준다. 런을 바꾸지 않는다.</summary>
        /// <param name="anyHidden">다음 전투에 아직 종류가 숨겨진 무리가 있는가(<c>EnemyIntel.AnyHidden</c>).</param>
        public ScoutCheck CheckScout(bool anyHidden)
        {
            if (HasPendingBattle) return ScoutCheck.BattlePending;
            if (!anyHidden) return ScoutCheck.NothingHidden;
            if (!HasPrepTime(ScoutHours)) return ScoutCheck.NotEnoughTime;
            return ScoutCheck.Ok;
        }

        /// <summary>
        /// 정찰 한 번. 준비 시간을 쓰고 이번 준비를 정찰한 것으로 남긴다. 적 공개(<c>EnemyIntel.RevealAll</c>)는 부른 쪽이 한다.
        /// <see cref="CheckScout"/>가 Ok가 아니면 false이고 런은 바뀌지 않는다.
        /// </summary>
        public bool TryScout(bool anyHidden)
        {
            if (CheckScout(anyHidden) != ScoutCheck.Ok) return false;
            if (!TrySpendPrepTime(ScoutHours)) return false;
            ScoutedPreparation = BattlesFought;
            Changed?.Invoke();
            return true;
        }

        void RestoreScouting(PrepTimeRecord record)
        {
            if (record != null && record.scouted && record.preparation >= 0) ScoutedPreparation = record.preparation;
        }
    }
}

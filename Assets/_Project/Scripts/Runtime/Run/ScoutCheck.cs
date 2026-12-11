namespace ProjectNeo.Run
{
    /// <summary>정찰을 할 수 있는지(PREP-07). 저장하지 않지만 값은 고정해 두고 새 값은 끝에 더한다.</summary>
    public enum ScoutCheck
    {
        Ok = 0,
        /// <summary>전투 입력이 나간 뒤라 정찰할 수 없다.</summary>
        BattlePending = 1,
        /// <summary>다음 전투에 숨겨진 적 무리가 없다(이미 정찰했거나 처음부터 없음).</summary>
        NothingHidden = 2,
        /// <summary>이번 준비에 남은 시간이 정찰 시간보다 적다(Q-53).</summary>
        NotEnoughTime = 3,
    }
}

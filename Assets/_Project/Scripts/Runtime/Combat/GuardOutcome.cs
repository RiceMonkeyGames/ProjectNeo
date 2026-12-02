namespace ProjectNeo.Combat
{
    /// <summary>방패로 받은 한 번의 공격 결과(COMBAT-22). 값은 저장·직렬화용으로 고정한다.</summary>
    public enum GuardOutcome
    {
        /// <summary>막지 못했다(방어 중이 아니거나 방어 각도 밖). 피해를 그대로 받는다.</summary>
        NotBlocked = 0,
        /// <summary>막았다. 피해가 줄어든다.</summary>
        Blocked = 1,
        /// <summary>막았지만 방어가 깨졌다. 이 공격의 피해는 줄어든다.</summary>
        Broken = 2,
        /// <summary>패리했다. 피해가 없고 공격한 쪽이 경직된다.</summary>
        Parried = 3,
    }
}

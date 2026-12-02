namespace ProjectNeo.Combat
{
    /// <summary>받는 피해를 체력에 적용하기 전에 막거나 줄인다(COMBAT-21).</summary>
    public interface IDamageGuard
    {
        /// <summary>지금 막는 중인지(외형이 막기 자세를 고를 때 읽는다).</summary>
        bool IsGuarding { get; }

        /// <summary>막은 뒤 남은 피해. 막지 않았으면 그대로 돌려준다.</summary>
        /// <param name="melee">근접 공격의 타격인지(COMBAT-22 패리).</param>
        float FilterDamage(float damage, CharacterActor attacker, bool melee);
    }
}

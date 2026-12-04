namespace ProjectNeo.Combat
{
    /// <summary>
    /// 유닛 공격을 시작하기 직전에 묻는 관문(COMBAT-24, 보스 방향 공격의 준비 자세). false면 이번에는 공격하지 않는다.
    /// 다른 조건(쿨다운·사거리)을 모두 통과한 뒤에만 부른다.
    /// </summary>
    public interface IAttackGate
    {
        bool Allows(CharacterActor target);
    }
}

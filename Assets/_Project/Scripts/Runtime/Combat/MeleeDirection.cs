namespace ProjectNeo.Combat
{
    /// <summary>방향 근접 공격의 방향(COMBAT-23). 저장되는 값이므로 숫자를 바꾸지 않는다.</summary>
    public enum MeleeDirection
    {
        /// <summary>오른쪽에서 휘두르기(마우스를 오른쪽으로).</summary>
        Right = 0,
        /// <summary>왼쪽에서 휘두르기(마우스를 왼쪽으로).</summary>
        Left = 1,
        /// <summary>위에서 내려찍기(마우스를 위로).</summary>
        Overhead = 2,
        /// <summary>찌르기(마우스를 아래로).</summary>
        Thrust = 3,
    }
}

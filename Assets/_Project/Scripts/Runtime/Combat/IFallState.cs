namespace ProjectNeo.Combat
{
    /// <summary>떨어지는 중인지 알려 주는 상위 계층(성벽) 낙하 컴포넌트(TOOL-runtime-layering).</summary>
    public interface IFallState
    {
        bool IsFalling { get; }
    }
}

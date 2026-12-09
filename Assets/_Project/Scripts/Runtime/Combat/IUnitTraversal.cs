using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 사다리처럼 유닛 이동을 잠시 맡는 상위 계층(공성·성벽) 컴포넌트. 전투 코드는 이 인터페이스로만 부른다(TOOL-runtime-layering).
    /// </summary>
    public interface IUnitTraversal
    {
        /// <summary>지금 이 이동으로 움직이는 중인지.</summary>
        bool IsTraversing { get; }

        /// <summary>움직이는 중이거나 경로(사다리 자리 등)를 잡아 둔 상태인지.</summary>
        bool HoldsRoute { get; }

        /// <summary>이동 중이면 지시를 끝난 뒤로 미루고 true를 돌려준다.</summary>
        bool Defer(UnitDirective directive, bool point, Vector3 destination, float? facing = null);

        void Interrupt();
    }
}

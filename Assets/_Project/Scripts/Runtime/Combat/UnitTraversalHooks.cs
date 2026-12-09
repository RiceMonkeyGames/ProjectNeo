using System;
using ProjectNeo.Characters;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 공성·성벽 이동(사다리, 성벽 낙하)이 아군 판단과 플레이어 입력보다 먼저 이동을 맡을 자리.
    /// 상위 계층이 플레이 시작 때 채운다(TOOL-runtime-layering). 비어 있으면 아무 일도 하지 않는다.
    /// </summary>
    public static class UnitTraversalHooks
    {
        /// <summary>아군 사다리 이동. true면 이번 프레임 판단을 건너뛴다.</summary>
        public static Func<UnitCombatAI, bool> AllyLadder;

        /// <summary>아군 성벽 낙하 이동. true면 이번 프레임 판단을 건너뛴다.</summary>
        public static Func<UnitCombatAI, bool> AllyWallDrop;

        /// <summary>플레이어 사다리 이동(입력 잡힘 여부, 앞뒤 입력). true면 이번 프레임 이동을 건너뛴다.</summary>
        public static Func<PlayerInputController, bool, float, bool> PlayerLadder;
    }
}

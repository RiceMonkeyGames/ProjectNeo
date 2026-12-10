using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 전투·공성 연출이 쓰는 효과 묶음(ART-10). 비어 있는 칸의 효과는 내지 않는다.
    /// 맞은 위치는 전투 신호에 없으므로 유닛 키에 비율을 곱해 가슴 높이로 추정한다(2026-12-09 결정).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Vfx/Battle Vfx Cue Set", fileName = "BattleVfxCueSet")]
    public sealed class BattleVfxCueSet : ScriptableObject
    {
        public const string ResourcePath = "Vfx/BattleVfxCueSet";

        [Header("Combat")]
        [SerializeField, Tooltip("방패로 막거나 패리한 공격(불꽃).")] VfxCueDefinition blockSpark;
        [SerializeField, Tooltip("피해가 들어간 공격(작은 피, 잔혹 표현 없음).")] VfxCueDefinition fleshHit;
        [SerializeField, Tooltip("경직(머리 위 별). 유닛을 따라간다.")] VfxCueDefinition stagger;
        [SerializeField, Tooltip("회복약 사용(플레이어를 따라간다).")] VfxCueDefinition heal;

        [Header("Siege")]
        [SerializeField, Tooltip("대포 포구 불꽃과 연기. 조명을 허용하는 유일한 효과.")] VfxCueDefinition cannonMuzzle;
        [SerializeField, Tooltip("대포 장전이 끝나는 순간 포구에서 한 번 튀는 불꽃(2026-12-09 결정).")] VfxCueDefinition cannonReady;
        [SerializeField, Tooltip("포탄이 터진 자리.")] VfxCueDefinition shellExplosion;
        [SerializeField, Tooltip("성벽·탑이 무너질 때의 돌 파편.")] VfxCueDefinition wallCollapse;
        [SerializeField, Tooltip("성벽·성문이 무너질 때의 먼지.")] VfxCueDefinition collapseDust;
        [SerializeField, Tooltip("성문이 부서질 때의 나무 파편.")] VfxCueDefinition gateBreak;

        [Header("Placement")]
        [SerializeField, Range(0f, 1.5f), Tooltip("맞은 자리 높이 = 유닛 키 × 이 비율.")] float chestHeightFraction = 0.65f;
        [SerializeField, Min(0f), Tooltip("때린 쪽을 향해 몸 표면으로 내미는 거리(유닛 반지름에 더한다).")] float surfaceOffset = 0.05f;
        [SerializeField, Min(0f), Tooltip("머리 위 효과를 키보다 더 올리는 높이.")] float overheadOffset = 0.25f;

        public VfxCueDefinition BlockSpark => blockSpark;
        public VfxCueDefinition FleshHit => fleshHit;
        public VfxCueDefinition Stagger => stagger;
        public VfxCueDefinition Heal => heal;
        public VfxCueDefinition CannonMuzzle => cannonMuzzle;
        public VfxCueDefinition CannonReady => cannonReady;
        public VfxCueDefinition ShellExplosion => shellExplosion;
        public VfxCueDefinition WallCollapse => wallCollapse;
        public VfxCueDefinition CollapseDust => collapseDust;
        public VfxCueDefinition GateBreak => gateBreak;
        public float ChestHeightFraction => chestHeightFraction;
        public float SurfaceOffset => surfaceOffset;
        public float OverheadOffset => overheadOffset;

        public static BattleVfxCueSet Create(
            VfxCueDefinition blockSpark = null,
            VfxCueDefinition fleshHit = null,
            VfxCueDefinition stagger = null,
            VfxCueDefinition heal = null,
            VfxCueDefinition cannonMuzzle = null,
            VfxCueDefinition shellExplosion = null,
            VfxCueDefinition wallCollapse = null,
            VfxCueDefinition collapseDust = null,
            VfxCueDefinition gateBreak = null,
            VfxCueDefinition cannonReady = null,
            float chestHeightFraction = 0.65f,
            float surfaceOffset = 0.05f,
            float overheadOffset = 0.25f)
        {
            var set = CreateInstance<BattleVfxCueSet>();
            set.blockSpark = blockSpark;
            set.fleshHit = fleshHit;
            set.stagger = stagger;
            set.heal = heal;
            set.cannonMuzzle = cannonMuzzle;
            set.shellExplosion = shellExplosion;
            set.wallCollapse = wallCollapse;
            set.collapseDust = collapseDust;
            set.gateBreak = gateBreak;
            set.cannonReady = cannonReady;
            set.chestHeightFraction = Mathf.Clamp(chestHeightFraction, 0f, 1.5f);
            set.surfaceOffset = Mathf.Max(0f, surfaceOffset);
            set.overheadOffset = Mathf.Max(0f, overheadOffset);
            return set;
        }
    }
}

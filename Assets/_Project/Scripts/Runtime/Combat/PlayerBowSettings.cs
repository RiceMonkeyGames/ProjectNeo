using ProjectNeo.Economy;
using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어 활·화살·보급 수치(COMBAT-20, 모두 임시값).</summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Player Bow Settings")]
    public sealed class PlayerBowSettings : ScriptableObject
    {
        [Tooltip("런을 시작할 때 활 칸에 끼워 주는 활.")]
        [SerializeField] ItemDefinition startingBow;
        [SerializeField, Min(0)] int maxArrows = 30;
        [Tooltip("다 당기는 데 걸리는 시간(초).")]
        [SerializeField, Min(0.01f)] float fullDrawSeconds = 1f;
        [Tooltip("이보다 짧게 당기고 놓으면 쏘지 않는다(초).")]
        [SerializeField, Min(0f)] float minimumDrawSeconds = 0.15f;
        [SerializeField, Range(0.1f, 1f)] float looseSpeedRatio = 0.5f;
        [SerializeField, Range(0f, 45f)] float looseSpread = 5f;
        [SerializeField, Range(0f, 45f)] float fullSpread = 0.4f;
        [Tooltip("조준선이 아무것도 맞히지 않을 때 겨누는 거리(m).")]
        [SerializeField, Min(1f)] float aimDistance = 100f;
        [Header("화살 보급 지점")]
        [SerializeField] Vector3 supplyPosition;
        [SerializeField, Min(0.1f)] float supplyRadius = 2f;
        [SerializeField, Min(0.01f)] float supplyHoldSeconds = 2f;
        [SerializeField] GameObject supplyVisual;
        [Header("활 든 모습")]
        [SerializeField] RuntimeAnimatorController bowController;
        [SerializeField] CharacterAnimationProfile bowAnimation;
        [SerializeField] GameObject bowModel;
        [SerializeField] Vector3 bowModelEuler = new Vector3(0f, 270f, 270f);

        public ItemDefinition StartingBow => startingBow;
        public int MaxArrows => maxArrows;
        public float FullDrawSeconds => fullDrawSeconds;
        public float MinimumDrawSeconds => minimumDrawSeconds;
        public float LooseSpeedRatio => looseSpeedRatio;
        public float LooseSpread => looseSpread;
        public float FullSpread => fullSpread;
        public float AimDistance => aimDistance;
        public Vector3 SupplyPosition => supplyPosition;
        public float SupplyRadius => supplyRadius;
        public float SupplyHoldSeconds => supplyHoldSeconds;
        public GameObject SupplyVisual => supplyVisual;
        public RuntimeAnimatorController BowController => bowController;
        public CharacterAnimationProfile BowAnimation => bowAnimation;
        public GameObject BowModel => bowModel;
        public Vector3 BowModelEuler => bowModelEuler;

        /// <summary>코드에서 설정을 만든다(테스트용). 모습과 보급 외형은 비워 둔다.</summary>
        public static PlayerBowSettings Create(ItemDefinition startingBow = null, int maxArrows = 30, float fullDrawSeconds = 1f,
            float minimumDrawSeconds = 0.15f, float looseSpeedRatio = 0.5f, float looseSpread = 5f, float fullSpread = 0.4f,
            Vector3 supplyPosition = default, float supplyRadius = 2f, float supplyHoldSeconds = 2f)
        {
            var value = CreateInstance<PlayerBowSettings>();
            value.startingBow = startingBow;
            value.maxArrows = Mathf.Max(0, maxArrows);
            value.fullDrawSeconds = Mathf.Max(0.01f, fullDrawSeconds);
            value.minimumDrawSeconds = Mathf.Max(0f, minimumDrawSeconds);
            value.looseSpeedRatio = Mathf.Clamp(looseSpeedRatio, 0.1f, 1f);
            value.looseSpread = Mathf.Clamp(looseSpread, 0f, 45f);
            value.fullSpread = Mathf.Clamp(fullSpread, 0f, 45f);
            value.supplyPosition = supplyPosition;
            value.supplyRadius = Mathf.Max(0.1f, supplyRadius);
            value.supplyHoldSeconds = Mathf.Max(0.01f, supplyHoldSeconds);
            return value;
        }
    }
}

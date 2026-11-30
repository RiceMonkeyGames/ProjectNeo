using UnityEngine;

namespace ProjectNeo.Characters
{
    [CreateAssetMenu(menuName = "ProjectNeo/Player Control Settings")]
    public sealed class PlayerControlSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] float mouseSensitivity = 0.12f;
        [SerializeField, Min(0.1f)] float cameraDistance = 5f;
        [SerializeField, Min(0f)] float cameraHeight = 1.6f;
        [SerializeField] float minimumPitch = -25f;
        [SerializeField] float maximumPitch = 65f;
        [SerializeField] float initialPitch = 18f;
        [SerializeField, Min(0.01f)] float cameraCollisionRadius = 0.2f;
        [SerializeField, Min(0f)] float gravity = 25f;
        // One-cell stairs rise 3m over 3m. Keep a degree of tolerance at the 45-degree boundary.
        [SerializeField, Range(0f, 90f)] float maximumWalkSlope = 46f;
        [SerializeField, Range(0.1f, 1f)] float crouchHeightRatio = 0.6f;
        [SerializeField, Range(0f, 1f)] float crouchSpeedMultiplier = 0.5f;
        [SerializeField, Min(1f)] float sprintSpeedMultiplier = 1.5f;
        [SerializeField, Min(0f)] float crouchViewTransitionSeconds = 0.18f;
        // 점프 높이(COMBAT-05). 3m 성벽 한 칸은 넘지 못하는 값으로 둔다.
        [SerializeField, Min(0f)] float jumpHeight = 1.2f;
        // 점프 중 입력이 수평 속도에 섞이는 비율. 나머지는 뛸 때의 속도를 유지한다.
        [SerializeField, Range(0f, 1f)] float airControl = 0.3f;
        // 1인칭 카메라를 몸 앞으로 내미는 거리(SIEGE-36). 플레이어 모델의 머리·투구가 화면을 가리지 않게 얼굴 앞에 둔다.
        [SerializeField, Min(0f)] float cameraForwardOffset = 0.22f;
        // 3인칭(COMBAT-26, 사용자 2026-11-30: 오른쪽 어깨, 4m). 벽에 막히면 당겨지고, 너무 가까우면 1인칭 몸처럼 머리를 숨긴다.
        [SerializeField, Min(0.1f)] float thirdPersonDistance = 4f;
        [SerializeField] float thirdPersonShoulderOffset = 0.5f;
        [SerializeField, Min(0f)] float thirdPersonReturnSpeed = 8f;
        [SerializeField, Min(0f)] float thirdPersonBodyHideDistance = 0.8f;
        public float ThirdPersonDistance => thirdPersonDistance;
        public float ThirdPersonShoulderOffset => thirdPersonShoulderOffset;
        public float ThirdPersonReturnSpeed => thirdPersonReturnSpeed;
        public float ThirdPersonBodyHideDistance => thirdPersonBodyHideDistance;
        public float MouseSensitivity => mouseSensitivity;
        public float CameraForwardOffset => cameraForwardOffset;
        public float CameraDistance => cameraDistance;
        public float CameraHeight => cameraHeight;
        public float MinimumPitch => minimumPitch;
        public float MaximumPitch => maximumPitch;
        public float InitialPitch => initialPitch;
        public float CameraCollisionRadius => cameraCollisionRadius;
        public float Gravity => gravity;
        public float MaximumWalkSlope => maximumWalkSlope;
        public float CrouchHeightRatio => crouchHeightRatio;
        public float CrouchSpeedMultiplier => crouchSpeedMultiplier;
        public float SprintSpeedMultiplier => sprintSpeedMultiplier;
        public float CrouchViewTransitionSeconds => crouchViewTransitionSeconds;
        public float JumpHeight => jumpHeight;
        public float AirControl => airControl;

        public static PlayerControlSettings Create(float maximumWalkSlope = 46f,
            float crouchHeightRatio = 0.6f, float crouchSpeedMultiplier = 0.5f, float sprintSpeedMultiplier = 1.5f,
            float crouchViewTransitionSeconds = 0.18f, float jumpHeight = 1.2f, float airControl = 0.3f)
        {
            var value = CreateInstance<PlayerControlSettings>();
            value.maximumWalkSlope = Mathf.Clamp(maximumWalkSlope, 0f, 90f);
            value.crouchHeightRatio = Mathf.Clamp(crouchHeightRatio, 0.1f, 1f);
            value.crouchSpeedMultiplier = Mathf.Clamp01(crouchSpeedMultiplier);
            value.sprintSpeedMultiplier = Mathf.Max(1f, sprintSpeedMultiplier);
            value.crouchViewTransitionSeconds = Mathf.Max(0f, crouchViewTransitionSeconds);
            value.jumpHeight = Mathf.Max(0f, jumpHeight);
            value.airControl = Mathf.Clamp01(airControl);
            return value;
        }
    }
}

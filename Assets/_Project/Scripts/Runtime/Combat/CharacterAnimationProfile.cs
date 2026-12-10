using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 한 모델 애니메이션 묶음(남·여·비행)의 클립 정보와 연출 수치(ART-04).
    /// 클립 길이와 무기 닿는 순간은 설정 메뉴가 클립을 재서 채운다.
    /// </summary>
    public sealed class CharacterAnimationProfile : ScriptableObject
    {
        [SerializeField] bool groundLocomotion = true;
        [SerializeField] bool combatIdle = true;
        [SerializeField] bool crouch = true;
        [Tooltip("근접 공격 상태(Attack0, Attack1...)마다 무기가 닿는 순간(초).")]
        [SerializeField] float[] meleeContactSeconds = new float[0];
        [SerializeField] float[] meleeClipSeconds = new float[0];
        [SerializeField, Min(0)] int deathCount;
        [SerializeField, Min(0.05f)] float hitSeconds = 0.6f;
        [SerializeField, Min(0.05f)] float bowLoadSeconds = 0.83f;
        [SerializeField, Min(0.05f)] float bowReleaseSeconds = 0.8f;
        [Tooltip("마지막 공격 뒤 전투 대기 자세를 유지하는 시간(초).")]
        [SerializeField, Min(0f)] float engagedSeconds = 2.5f;
        [Header("활 위·아래 조준 클립의 화살 선 각도 (COMBAT-11)")]
        [Tooltip("아래 조준 클립(AimPitch -1)에서 시위 손→활 손 선의 높이각(도). 설정 메뉴가 잰다.")]
        [SerializeField, Range(-90f, 0f)] float bowPitchDown = -48.5f;
        [Tooltip("정면 클립(AimPitch 0)의 높이각(도). 정면 클립도 살짝 아래를 본다.")]
        [SerializeField, Range(-30f, 30f)] float bowPitchMiddle = -3.8f;
        [Tooltip("위 조준 클립(AimPitch +1)의 높이각(도).")]
        [SerializeField, Range(0f, 90f)] float bowPitchUp = 41.5f;
        [SerializeField, Min(0f)] float crossFadeSeconds = 0.25f;
        [Tooltip("이 속도(m/s) 이상으로 움직이는 궁수는 활을 당긴 채 두지 않고 내린다(달리며 조준하는 어색한 자세 방지).")]
        [SerializeField, Min(0f)] float bowLowerSpeed = 1.5f;
        [Header("허리에 찬 근접 무기 (ART-04)")]
        [Tooltip("대상이 이 거리(m) 안이면 무기를 뽑는다.")]
        [SerializeField, Min(0f)] float drawDistance = 8f;
        [Tooltip("뽑을 이유가 없어진 뒤 이 시간(초)이 지나면 다시 넣는다.")]
        [SerializeField, Min(0f)] float sheatheDelay = 3f;
        [Tooltip("뽑기 클립에서 손이 칼자루를 잡는 순간(초). 0이면 뽑기·넣기 동작이 없다. 설정 메뉴가 잰다.")]
        [SerializeField, Min(0f)] float unsheatheGrabSeconds;
        [SerializeField, Min(0f)] float unsheatheSeconds;
        [Tooltip("넣기 클립에서 손이 칼을 놓는 순간(초). 설정 메뉴가 잰다.")]
        [SerializeField, Min(0f)] float sheatheReleaseSeconds;
        [SerializeField, Min(0f)] float sheatheSeconds;
        [Header("방패 막기 (COMBAT-21)")]
        [Tooltip("막은 공격에 밀리는 클립 길이(초). 0이면 막기 자세가 없는 묶음이다.")]
        [SerializeField, Min(0f)] float blockHitSeconds;
        [Header("Player locomotion (ART-14)")]
        [SerializeField] bool playerLocomotion;
        [SerializeField, Min(0f)] float airGroundGraceSeconds = 0.1f;
        [SerializeField, Min(0f)] float landingSeconds = 0.18f;
        [SerializeField, Min(0f)] float airBlendSeconds = 0.08f;
        [SerializeField, Min(0.1f)] float maximumGaitSpeed = 7.27f;
        [Header("사다리 오르기 (ART-11)")]
        [Tooltip("오르기 반복 클립이 오르는 속도(m/s). 0이면 오르기 동작이 없는 묶음이다. 설정 메뉴가 잰다.")]
        [SerializeField, Min(0f)] float climbUpSpeed;
        [Tooltip("내리기 반복 클립이 내려가는 속도(m/s). 설정 메뉴가 잰다.")]
        [SerializeField, Min(0f)] float climbDownSpeed;
        [Tooltip("이 세로 속도(m/s) 아래면 사다리에 매달려 멈춘 자세를 보인다.")]
        [SerializeField, Min(0f)] float climbStillSpeed = 0.05f;
        [Tooltip("오르기 클립 재생 배율의 아래·위 한계.")]
        [SerializeField, Min(0.05f)] float minimumClimbRate = 0.5f;
        [SerializeField, Min(0.05f)] float maximumClimbRate = 2.5f;
        [Tooltip("오르기 클립에서 발끝이 몸 기준점 앞으로 나간 거리(사람 비율 1 기준). 모델을 그만큼 사다리 바깥으로 물린다. 설정 메뉴가 잰다.")]
        [SerializeField, Min(0f)] float climbReach;
        [Tooltip("사다리 중심선에서 디딤면까지 더 띄우는 거리(m, 사다리 두께의 절반 정도).")]
        [SerializeField, Min(0f)] float climbSurfaceOffset = 0.06f;
        [Tooltip("떨어지는 동안 공중 자세(Fall 상태)를 보이는지. 플레이어는 자체 공중 동작을 쓴다.")]
        [SerializeField] bool fallPose;

        public bool HasClimbMotion => climbUpSpeed > 0f && climbDownSpeed > 0f;
        public float ClimbUpSpeed => climbUpSpeed;
        public float ClimbDownSpeed => climbDownSpeed;
        public float ClimbStillSpeed => climbStillSpeed;
        public float MinimumClimbRate => minimumClimbRate;
        public float MaximumClimbRate => maximumClimbRate;
        public bool HasFallPose => fallPose;
        public float ClimbReach => climbReach;
        public float ClimbSurfaceOffset => climbSurfaceOffset;

        /// <summary>설정 메뉴가 잰 오르기·내리기 클립 속도(m/s)와 발끝 거리(사람 비율 1 기준)를 넣는다. 속도가 0이면 오르기 동작을 끈다.</summary>
        public void SetClimbMotion(float upSpeed, float downSpeed, float reach)
        {
            climbUpSpeed = Mathf.Max(0f, upSpeed);
            climbDownSpeed = Mathf.Max(0f, downSpeed);
            climbReach = Mathf.Max(0f, reach);
        }

        public void SetFallPose(bool enabled) => fallPose = enabled;

        public bool PlayerLocomotion => playerLocomotion;
        public float AirGroundGraceSeconds => airGroundGraceSeconds;
        public float LandingSeconds => landingSeconds;
        public float AirBlendSeconds => airBlendSeconds;
        public float MaximumGaitSpeed => maximumGaitSpeed;
        public void SetPlayerLocomotion(bool enabled, float groundGrace = 0.1f, float landing = 0.18f, float blend = 0.08f)
        {
            playerLocomotion = enabled;
            airGroundGraceSeconds = Mathf.Max(0f, groundGrace);
            landingSeconds = Mathf.Max(0f, landing);
            airBlendSeconds = Mathf.Max(0f, blend);
        }

        public void SetMaximumGaitSpeed(float speed) => maximumGaitSpeed = Mathf.Max(0.1f, speed);

        public bool HasBlockMotion => blockHitSeconds > 0f;
        public float BlockHitSeconds => blockHitSeconds;

        /// <summary>막기 클립 길이를 넣는다. 0이면 막기 자세가 없다.</summary>
        public void SetBlockMotion(float hitLength) => blockHitSeconds = Mathf.Max(0f, hitLength);

        public float DrawDistance => drawDistance;
        public float SheatheDelay => sheatheDelay;
        public bool HasSheathMotion => unsheatheSeconds > 0f && sheatheSeconds > 0f;
        public float UnsheatheGrabSeconds => unsheatheGrabSeconds;
        public float UnsheatheSeconds => unsheatheSeconds;
        public float SheatheReleaseSeconds => sheatheReleaseSeconds;
        public float SheatheSeconds => sheatheSeconds;

        /// <summary>설정 메뉴가 잰 뽑기·넣기 클립 시각을 넣는다.</summary>
        public void SetSheathMotion(float grabSeconds, float unsheatheLength, float releaseSeconds, float sheatheLength)
        {
            unsheatheGrabSeconds = Mathf.Max(0f, grabSeconds);
            unsheatheSeconds = Mathf.Max(0f, unsheatheLength);
            sheatheReleaseSeconds = Mathf.Max(0f, releaseSeconds);
            sheatheSeconds = Mathf.Max(0f, sheatheLength);
        }
        public bool GroundLocomotion => groundLocomotion;
        public bool CombatIdle => combatIdle;
        public bool Crouch => crouch;
        public int MeleeCount => Mathf.Min(meleeContactSeconds.Length, meleeClipSeconds.Length);
        public float MeleeContactSeconds(int index) => meleeContactSeconds[index];
        public float MeleeClipSeconds(int index) => meleeClipSeconds[index];
        public int DeathCount => deathCount;
        public float HitSeconds => hitSeconds;
        public float BowLoadSeconds => bowLoadSeconds;
        public float BowReleaseSeconds => bowReleaseSeconds;
        public float EngagedSeconds => engagedSeconds;
        public float BowPitchDown => bowPitchDown;
        public float BowPitchMiddle => bowPitchMiddle;
        public float BowPitchUp => bowPitchUp;

        /// <summary>설정 메뉴가 잰 활 조준 클립 각도(도)를 넣는다. 아래 ≤ 정면 ≤ 위 순서로 맞춘다.</summary>
        public void SetBowPitch(float down, float middle, float up)
        {
            bowPitchMiddle = Mathf.Clamp(middle, -30f, 30f);
            bowPitchDown = Mathf.Clamp(down, -90f, bowPitchMiddle);
            bowPitchUp = Mathf.Clamp(up, bowPitchMiddle, 90f);
        }
        public float CrossFadeSeconds => crossFadeSeconds;
        public float BowLowerSpeed => bowLowerSpeed;

        public static CharacterAnimationProfile Create(bool groundLocomotion = true, bool combatIdle = true, bool crouch = true,
            float[] meleeContactSeconds = null, float[] meleeClipSeconds = null, int deathCount = 0,
            float hitSeconds = 0.6f, float bowLoadSeconds = 0.83f, float bowReleaseSeconds = 0.8f,
            float engagedSeconds = 2.5f, float crossFadeSeconds = 0.25f, float bowLowerSpeed = 1.5f)
        {
            var profile = CreateInstance<CharacterAnimationProfile>();
            profile.Set(groundLocomotion, combatIdle, crouch, meleeContactSeconds, meleeClipSeconds, deathCount,
                hitSeconds, bowLoadSeconds, bowReleaseSeconds, engagedSeconds, crossFadeSeconds);
            profile.bowLowerSpeed = Mathf.Max(0f, bowLowerSpeed);
            return profile;
        }

        /// <summary>설정 메뉴가 기존 에셋을 다시 채울 때 쓴다.</summary>
        public void Set(bool groundLocomotion, bool combatIdle, bool crouch, float[] meleeContactSeconds, float[] meleeClipSeconds,
            int deathCount, float hitSeconds, float bowLoadSeconds, float bowReleaseSeconds,
            float engagedSeconds, float crossFadeSeconds)
        {
            this.groundLocomotion = groundLocomotion;
            this.combatIdle = combatIdle;
            this.crouch = crouch;
            this.meleeContactSeconds = meleeContactSeconds ?? new float[0];
            this.meleeClipSeconds = meleeClipSeconds ?? new float[0];
            this.deathCount = Mathf.Max(0, deathCount);
            this.hitSeconds = Mathf.Max(0.05f, hitSeconds);
            this.bowLoadSeconds = Mathf.Max(0.05f, bowLoadSeconds);
            this.bowReleaseSeconds = Mathf.Max(0.05f, bowReleaseSeconds);
            this.engagedSeconds = Mathf.Max(0f, engagedSeconds);
            this.crossFadeSeconds = Mathf.Max(0f, crossFadeSeconds);
        }
    }
}

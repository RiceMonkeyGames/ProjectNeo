using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectNeo.Characters
{
    /// <summary>
    /// 플레이어 카메라. 기본은 1인칭이고, <see cref="AllowThirdPerson"/>을 켠 씬(Game)에서는 고른 시점(COMBAT-26)에 따라
    /// 오른쪽 어깨 뒤 3인칭도 그린다. 3인칭으로 대포를 조작하는 동안은 대포 가운데 뒤에서 본다(<see cref="SetCannonView"/>, COMBAT-27).
    /// </summary>
    public sealed class FirstPersonCamera : PlayerViewCamera
    {
        static readonly System.Collections.Generic.List<FirstPersonCamera> active =
            new System.Collections.Generic.List<FirstPersonCamera>();
        static readonly RaycastHit[] obstacles = new RaycastHit[64];
        [SerializeField] Transform target;
        [SerializeField] PlayerControlSettings settings;
        Renderer[] bodyRenderers;
        ShadowCastingMode[] originalShadows;
        float yaw, pitch;
        PlayerInputController player;
        float eyeHeight, startEyeHeight, targetEyeHeight, transitionElapsed;
        float DesiredEyeHeight => player != null ? player.EyeHeight : settings.CameraHeight;
        public override float Yaw => yaw;
        public float Pitch => pitch;
        /// <summary>이 카메라가 3인칭을 쓸 수 있는가. 꺼져 있으면 늘 1인칭이다.</summary>
        public bool AllowThirdPerson { get; set; }
        /// <summary>고른 시점과 상관없이 1인칭으로 본다(1인칭 조준을 직접 검사하는 테스트용).</summary>
        public bool ForceFirstPerson { get; set; }
        public bool IsThirdPerson => AllowThirdPerson && !ForceFirstPerson
            && PlayerViewPreference.Mode == PlayerViewMode.ThirdPerson;
        /// <summary>3인칭 카메라와 조준선의 기준점. 보통은 플레이어의 눈 자리이고, 대포 시점에서는 대포 위다.</summary>
        public Vector3 Pivot => IsCannonView ? cannonAnchor.position + Vector3.up * cannonHeight : EyePoint;
        /// <summary>3인칭으로 대포를 조작하며 대포 뒤에서 보고 있는가(COMBAT-27).</summary>
        public bool IsCannonView => IsThirdPerson && cannonAnchor != null;
        Transform cannonAnchor;
        float cannonDistance, cannonHeight;
        /// <summary>머리 없는 1인칭 몸을 보여 주는가. 1인칭이거나, 3인칭이 벽에 밀려 몸 안까지 들어왔을 때다.</summary>
        public bool HidesHead { get; private set; }
        float thirdPersonDistance;
        bool bodyApplied, wasThirdPerson, wasCannonView;

        /// <summary>
        /// 대포를 탄 동안 3인칭이면 대포 가운데 뒤에서 본다. 기준점은 대포 바닥에서 height 위이고, 카메라는 거기서 distance 뒤다.
        /// 1인칭은 그대로다. null을 넘기면 평소 시점으로 돌아간다.
        /// </summary>
        public void SetCannonView(Transform anchor, float distance = 0f, float height = 0f)
        {
            cannonAnchor = anchor;
            cannonDistance = Mathf.Max(0.1f, distance);
            cannonHeight = Mathf.Max(0f, height);
        }

        /// <summary>1인칭과 3인칭을 바꾸고 기억한다. 지금 바꿀 수 없으면 false.</summary>
        public bool ToggleView()
        {
            if (!AllowThirdPerson || ForceFirstPerson) return false;
            PlayerViewPreference.Set(PlayerViewPreference.Mode == PlayerViewMode.ThirdPerson
                ? PlayerViewMode.FirstPerson : PlayerViewMode.ThirdPerson);
            return true;
        }

        /// <summary>이 캐릭터의 몸을 1인칭으로 보고 있는가(몸에 박힌 화살을 숨길 때 쓴다).</summary>
        public static bool IsFirstPersonBody(Transform character)
        {
            foreach (FirstPersonCamera view in active)
                if (view.target == character && view.HidesHead) return true;
            return false;
        }

        /// <summary>시점을 직접 정한다. 대포 조작처럼 회전 범위를 따로 자를 때 쓴다. 위아래 한계는 설정을 따른다.</summary>
        public void SetOrientation(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, settings.MinimumPitch, settings.MaximumPitch);
        }

        public void Configure(Transform followTarget, PlayerControlSettings controlSettings)
        { target = followTarget; settings = controlSettings; }

        void Awake()
        {
            yaw = target.eulerAngles.y;
            player = target.GetComponent<PlayerInputController>();
            pitch = settings.InitialPitch;
            Transform visual = target.Find("Visual");
            Renderer[] all = visual != null ? visual.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            // SIEGE-36: 캐릭터 모델(Animator 아래)이 있으면 1인칭에서도 몸·팔·다리·무기가 보인다. 임시 몸체·체력 막대 같은
            // 나머지 표시만 숨긴다. 모델이 없으면 예전처럼 몸 전체를 그림자만 남긴다.
            bool hasModel = false;
            foreach (Renderer renderer in all) hasModel |= renderer.GetComponentInParent<Animator>(true) != null;
            var hidden = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer renderer in all)
                if (!hasModel || renderer.GetComponentInParent<Animator>(true) == null) hidden.Add(renderer);
            bodyRenderers = hidden.ToArray();
            hideCompletely = hasModel;
            // 모델의 머리·투구가 시야를 가리지 않게, 머리 없는 복사본을 화면에 그리고 원래 모델은 그림자만 그린다.
            if (hasModel && visual != null) firstPersonBody = FirstPersonBody.Attach(visual.GetComponentInChildren<Animator>(true));
            originalShadows = new ShadowCastingMode[bodyRenderers.Length];
            originalForceOff = new bool[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                originalShadows[i] = bodyRenderers[i].shadowCastingMode;
                originalForceOff[i] = bodyRenderers[i].forceRenderingOff;
            }
        }

        bool hideCompletely;
        bool[] originalForceOff;
        FirstPersonBody firstPersonBody;

        void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
            bodyApplied = false;
            wasThirdPerson = false;
            eyeHeight = startEyeHeight = targetEyeHeight = DesiredEyeHeight;
            transitionElapsed = settings.CrouchViewTransitionSeconds;
            Follow(0f);
        }

        void OnDisable()
        {
            active.Remove(this);
            HidesHead = false;
            bodyApplied = false;
            ShowBody();
        }

        void SetHeadHidden(bool hidden)
        {
            if (bodyApplied && HidesHead == hidden) return;
            bodyApplied = true;
            HidesHead = hidden;
            if (!hidden)
            {
                ShowBody();
                // 내 머리 위 체력 막대와 임시 몸체는 조준을 가리고 HUD와 겹치므로 3인칭에서도 숨긴다.
                if (hideCompletely) HideExtras();
                return;
            }
            HideExtras();
            if (firstPersonBody != null) firstPersonBody.SetFirstPerson(true);
        }

        void HideExtras()
        {
            foreach (Renderer body in bodyRenderers)
            {
                if (body == null) continue;
                if (hideCompletely) body.forceRenderingOff = true;
                else body.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        void ShowBody()
        {
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].shadowCastingMode = originalShadows[i];
                bodyRenderers[i].forceRenderingOff = originalForceOff[i];
            }
            if (firstPersonBody != null) firstPersonBody.SetFirstPerson(false);
        }

        public override void Look(Vector2 delta)
        {
            yaw += delta.x * settings.MouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * settings.MouseSensitivity, settings.MinimumPitch, settings.MaximumPitch);
        }

        void LateUpdate() => Follow(Time.deltaTime);
        void Follow(float deltaTime)
        {
            if (target != null)
            {
                float desired = DesiredEyeHeight;
                if (!Mathf.Approximately(desired, targetEyeHeight))
                {
                    startEyeHeight = eyeHeight;
                    targetEyeHeight = desired;
                    transitionElapsed = 0f;
                }
                transitionElapsed += deltaTime;
                float duration = settings.CrouchViewTransitionSeconds;
                float progress = duration > 0f ? Mathf.Clamp01(transitionElapsed / duration) : 1f;
                eyeHeight = Mathf.Lerp(startEyeHeight, targetEyeHeight, Mathf.SmoothStep(0f, 1f, progress));
                if (IsCannonView) { FollowCannon(deltaTime); return; }
                if (IsThirdPerson) { FollowThirdPerson(deltaTime); return; }
                wasThirdPerson = false;
                SetHeadHidden(true);
                // Smooth only posture height; walking, falls and teleports follow the target directly.
                // 얼굴 앞으로 조금 내밀어 내 모델의 머리 안쪽이 보이지 않게 한다(SIEGE-36).
                Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * settings.CameraForwardOffset;
                transform.SetPositionAndRotation(target.position + Vector3.up * eyeHeight + forward,
                    Quaternion.Euler(pitch, yaw, 0f));
            }
        }

        // 눈 자리에서 오른쪽 어깨로, 어깨에서 뒤로 차례로 재어 벽 뒤로 나가지 않게 한다.
        void FollowThirdPerson(float deltaTime)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            float offset = settings.ThirdPersonShoulderOffset;
            Vector3 side = rotation * Vector3.right * Mathf.Sign(offset);
            Vector3 shoulder = Pivot + side * Clearance(Pivot, side, Mathf.Abs(offset));
            PlaceBehind(shoulder, rotation, settings.ThirdPersonDistance, false, deltaTime);
        }

        // 대포 시점(COMBAT-27): 어깨 옆으로 비키지 않고 대포 위 기준점에서 바로 뒤로 물러난다.
        void FollowCannon(float deltaTime) =>
            PlaceBehind(Pivot, Quaternion.Euler(pitch, yaw, 0f), cannonDistance, true, deltaTime);

        void PlaceBehind(Vector3 origin, Quaternion rotation, float distance, bool cannon, float deltaTime)
        {
            Vector3 back = rotation * Vector3.back;
            float allowed = Clearance(origin, back, distance);
            // 시점을 막 바꿨거나(대포를 타고 내린 순간 포함) 화면이 다시 켜졌으면 바로 제자리에 둔다.
            thirdPersonDistance = wasThirdPerson && wasCannonView == cannon
                ? ThirdPersonViewRules.NextDistance(thirdPersonDistance, allowed, settings.ThirdPersonReturnSpeed, deltaTime) : allowed;
            wasThirdPerson = true;
            wasCannonView = cannon;
            Vector3 position = origin + back * thirdPersonDistance;
            transform.SetPositionAndRotation(position, rotation);
            // 대포 시점은 기준점이 머리 위라, 카메라가 실제로 몸 가까이 왔을 때만 머리를 숨긴다.
            float bodyDistance = cannon ? Vector3.Distance(position, EyePoint) : thirdPersonDistance;
            SetHeadHidden(bodyDistance < settings.ThirdPersonBodyHideDistance);
        }

        Vector3 EyePoint => target.position + Vector3.up * eyeHeight;

        float Clearance(Vector3 origin, Vector3 direction, float distance)
        {
            int count = Physics.SphereCastNonAlloc(origin, settings.CameraCollisionRadius, direction, obstacles, distance,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = obstacles[i].collider;
                // 내 몸과 다른 유닛은 카메라를 밀지 않는다. 대열 속에서 카메라가 튀지 않게 한다.
                if (hit.gameObject.scene != target.gameObject.scene
                    || hit.GetComponentInParent<ProjectNeo.Combat.CharacterActor>() != null) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, obstacles[i].distance - 0.05f));
            }
            return distance;
        }
    }
}

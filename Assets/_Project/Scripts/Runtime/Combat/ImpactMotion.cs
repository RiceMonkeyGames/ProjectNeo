using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>물리 벽과 NavMesh 가장자리를 넘지 않는 넉백과 짧은 이동불가. 공격 자체는 막지 않는다.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class ImpactMotion : MonoBehaviour
    {
        CharacterActor actor;
        NavMeshAgent agent;
        CharacterController motor;
        Vector3 direction;
        float pushElapsed, pushDuration, pushDistance, moved;
        public float Remaining { get; private set; }

        public static ImpactMotion On(CharacterActor target) => target.GetComponent<ImpactMotion>()
            ?? target.gameObject.AddComponent<ImpactMotion>();

        void Awake()
        {
            actor = GetComponent<CharacterActor>();
            agent = GetComponent<NavMeshAgent>();
            motor = GetComponent<CharacterController>();
        }

        public bool Apply(Vector3 incoming, float distance, float duration, float immobilize)
        {
            if (actor == null || actor.Health == null || actor.Health.IsDead || actor.IsBoss) return false;
            incoming.y = 0f;
            direction = incoming.sqrMagnitude > 0.0001f ? incoming.normalized : Vector3.zero;
            pushElapsed = moved = 0f;
            pushDuration = Mathf.Max(0.01f, duration);
            pushDistance = actor.IsOnLadder ? 0f : Mathf.Max(0f, distance);
            Remaining = Mathf.Max(Remaining, (pushDistance > 0f ? pushDuration : 0f) + Mathf.Max(0f, immobilize));
            actor.IsMovementLocked = Remaining > 0f;
            if (agent != null && agent.enabled && agent.isOnNavMesh && actor.IsMovementLocked)
            {
                agent.speed = 0f;
                agent.velocity = Vector3.zero;
            }
            return actor.IsMovementLocked;
        }

        void LateUpdate()
        {
            if (Remaining <= 0f) return;
            if (actor == null || actor.Health == null || actor.Health.IsDead) { Release(); return; }
            float delta = Mathf.Min(Time.deltaTime, Remaining);
            Remaining = Mathf.Max(0f, Remaining - delta);
            if (!actor.IsOnLadder && pushElapsed < pushDuration && pushDistance > 0f)
            {
                pushElapsed = Mathf.Min(pushDuration, pushElapsed + delta);
                float distance = ImpactMotionRules.DistanceAt(pushElapsed, pushDuration, pushDistance);
                Move(direction * (distance - moved));
                moved = distance;
            }
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.velocity = Vector3.zero;
            if (Remaining <= 0f) Release();
        }

        void Move(Vector3 offset)
        {
            if (offset.sqrMagnitude < 0.000001f) return;
            var fall = GetComponent<UnitFallController>();
            if (fall != null && fall.IsFalling) return;
            float length = offset.magnitude;
            Vector3 heading = offset / length;
            float radius = actor.Profile != null ? actor.Profile.Radius : 0.3f;
            foreach (RaycastHit hit in Physics.SphereCastAll(actor.AimPoint, radius, heading, length,
                ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.gameObject.scene != gameObject.scene
                    || hit.collider.GetComponentInParent<CharacterActor>() != null) continue;
                length = Mathf.Min(length, Mathf.Max(0f, hit.distance - 0.02f));
            }
            Vector3 destination = transform.position + heading * length;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                if (agent.Raycast(destination, out NavMeshHit hit)) destination = hit.position;
                agent.Move(destination - transform.position);
            }
            // 플레이어처럼 CharacterController로 움직이는 몸은 그 이동으로 민다(CONTENT-02). 위치를 직접 바꾸면 다음 이동에 덮인다.
            else if (motor != null && motor.enabled) motor.Move(destination - transform.position);
            else transform.position = destination;
        }

        void Release()
        {
            Remaining = 0f;
            if (actor != null) actor.IsMovementLocked = false;
            if (agent != null && agent.enabled && agent.isOnNavMesh && actor != null && actor.Stats != null)
                agent.speed = actor.Stats.GetValue(StatType.MoveSpeed);
        }

        void OnDisable() => Release();
    }
}

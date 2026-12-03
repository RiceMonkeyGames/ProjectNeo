using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Stages;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 제압형 보스(CONTENT-02, Medusa). 정한 거리 안 성벽 위 아군이 가장 많이 모인 자리에 원을 그려 예고하고,
    /// 예고가 끝날 때 원 안의 병사·영웅을 굳힌다(이동·공격 불가, 피해는 그대로). 플레이어는 굳지 않고 같은 시간 동안 느려진다.
    /// 굳음은 패리 경직(<see cref="CharacterActor.BeginStagger"/>)을 쓰므로 AI가 그 자리에 멈춰 선다. 값은 <see cref="BossDefinition"/>에 있다.
    /// </summary>
    public sealed class BossFreezeCaster : MonoBehaviour
    {
        /// <summary>원 안으로 보는 높이 차이(m). 성벽 아래 땅에 있는 아군은 걸리지 않는다.</summary>
        public const float HeightTolerance = 2f;
        const float RetrySeconds = 1f;
        static readonly Color TellColor = new Color(0.2f, 0.85f, 0.45f, 1f);

        readonly List<CharacterActor> candidates = new List<CharacterActor>();
        readonly List<Vector3> positions = new List<Vector3>();
        readonly object slowSource = new object();
        BossUnit boss;
        CharacterActor actor;
        GameObject marker;
        CharacterActor slowedPlayer;
        float slowRemaining;
        float timer;
        bool telling;
        Vector3 center;

        public bool IsTelling => telling;
        /// <summary>예고 중이면 원의 중심.</summary>
        public Vector3 TellCenter => center;
        /// <summary>마친 시전 수.</summary>
        public int CastCount { get; private set; }
        /// <summary>마지막 시전에서 굳은 병사·영웅 수.</summary>
        public int LastFrozenCount { get; private set; }
        /// <summary>마지막 시전에서 플레이어가 느려졌는지.</summary>
        public bool LastSlowedPlayer { get; private set; }

        void Awake()
        {
            boss = GetComponent<BossUnit>();
            actor = GetComponent<CharacterActor>();
        }

        void OnDisable()
        {
            StopTell();
            ClearSlow();
        }

        void Update()
        {
            float delta = Time.deltaTime;
            TickSlow(delta);
            BossDefinition definition = boss != null ? boss.Definition : null;
            if (definition == null || actor == null || actor.Health == null || actor.Health.IsDead)
            {
                StopTell();
                return;
            }
            timer -= delta;
            if (timer > 0f) return;
            if (telling) { Release(definition); return; }
            if (!TryBeginTell(definition)) timer = RetrySeconds;
        }

        bool TryBeginTell(BossDefinition definition)
        {
            candidates.Clear();
            positions.Clear();
            float range = definition.FreezeRange;
            foreach (CharacterActor other in CharacterActor.ActiveActors)
            {
                if (other == null || other.Team == actor.Team || other.Health == null || other.Health.IsDead) continue;
                // 성벽 위 병사·영웅 무리를 노린다. 플레이어는 원 안에 있으면 느려지지만 자리를 정하는 데는 세지 않는다.
                if (other.GetComponent<PlayerInputController>() != null || !BossFooting.IsOnWallTop(other.transform.position)) continue;
                if ((other.transform.position - transform.position).sqrMagnitude > range * range) continue;
                candidates.Add(other);
                positions.Add(other.transform.position);
            }
            int best = BossRules.BestFreezeCenter(positions, definition.FreezeRadius);
            if (best < 0) return false;
            center = positions[best];
            telling = true;
            timer = definition.FreezeTellSeconds;
            marker = BossTellMarker.Disc(name + "_FreezeTell", center, definition.FreezeRadius, TellColor);
            return true;
        }

        // 예고가 끝났다: 지금 원 안에 있는 아군에게 건다. 예고 동안 원 밖으로 나가면 피할 수 있다.
        void Release(BossDefinition definition)
        {
            StopTell();
            timer = definition.FreezeCooldown;
            CastCount++;
            LastFrozenCount = 0;
            LastSlowedPlayer = false;
            foreach (CharacterActor other in CharacterActor.ActiveActors)
            {
                if (other == null || other.Team == actor.Team || other.Health == null || other.Health.IsDead) continue;
                if (Mathf.Abs(other.transform.position.y - center.y) > HeightTolerance) continue;
                if (!BossRules.InCircle(center, other.transform.position, definition.FreezeRadius)) continue;
                if (other.GetComponent<PlayerInputController>() != null) { SlowPlayer(definition, other); continue; }
                if (other.BeginStagger(definition.FreezeSeconds)) LastFrozenCount++;
            }
        }

        void SlowPlayer(BossDefinition definition, CharacterActor player)
        {
            List<StatModifier> modifiers = BossRules.FreezePlayerModifiers(definition);
            if (modifiers.Count == 0 || player.Stats == null || definition.FreezeSeconds <= 0f) return;
            ClearSlow();
            slowedPlayer = player;
            slowRemaining = definition.FreezeSeconds;
            player.Stats.AddModifiers(modifiers, slowSource);
            LastSlowedPlayer = true;
        }

        void TickSlow(float delta)
        {
            if (slowedPlayer == null) return;
            slowRemaining -= delta;
            if (slowRemaining <= 0f) ClearSlow();
        }

        // 보스가 죽거나 꺼져도 플레이어 감속은 남은 시간만큼 이어지지 않고 바로 풀린다.
        void ClearSlow()
        {
            if (slowedPlayer != null && slowedPlayer.Stats != null) slowedPlayer.Stats.RemoveModifiersFrom(slowSource);
            slowedPlayer = null;
            slowRemaining = 0f;
        }

        void StopTell()
        {
            BossTellMarker.Remove(marker);
            marker = null;
            telling = false;
        }
    }
}

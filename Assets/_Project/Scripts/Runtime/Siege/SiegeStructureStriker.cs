using ProjectNeo.Combat;
using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// <see cref="SiegeAttackerBrain"/>의 구조물 치기. 성문 파괴병은 성문(또는 성문 칸을 막은 조각) 앞으로 가서 치고,
    /// 성벽 위에 올라온 적은 걸어서 닿는 대포를 부순다(SIEGE-02). 노리는 성문과 대포를 든다.
    /// </summary>
    sealed class SiegeStructureStriker
    {
        PlacedStructure gate;
        Collider[] gateBodies;
        PlacedSiegeWeapon cannon;

        /// <summary>지금 부수러 가는 수성 무기. 없으면 null.</summary>
        internal PlacedSiegeWeapon Cannon => cannon;
        /// <summary>노리던 성문이 없어졌거나 부서졌는지.</summary>
        internal bool GateLost => gate == null || gate.Health == null || gate.Health.IsDead;
        /// <summary>노리던 대포가 없어졌는지.</summary>
        internal bool CannonLost => cannon == null || cannon.IsRemoved;

        internal void ClearGate() => gate = null;
        internal void ClearCannon() => cannon = null;

        // ── 성문 ────────────────────────────────────────────────

        internal void DecideGate(SiegeAttackerBrain brain)
        {
            UnitCombatAI ai = brain.Ai;
            PlacedStructure target = FindGate(brain);
            if (target == null)
            {
                gate = null;
                brain.CurrentMode = SiegeAttackerBrain.Mode.Deciding;
                if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
                return;
            }
            if (brain.CurrentMode != SiegeAttackerBrain.Mode.ToGate || gate != target)
            {
                gate = target;
                gateBodies = gate.GetComponents<Collider>();
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToGate;
                ai.SetDirective(UnitDirective.Move, GateFront(brain));
            }
            else if (!GateInReach(brain) && ai.Directive != UnitDirective.Move)
                ai.SetDirective(UnitDirective.Move, GateFront(brain));
        }

        static PlacedStructure FindGate(SiegeAttackerBrain brain)
        {
            ConstructionWorld world = brain.World;
            foreach (PlacedStructure structure in world.Structures)
                if (structure != null && structure.Placement.Definition.Kind == BuildPieceKind.Gate
                    && structure.Health != null && !structure.Health.IsDead) return structure;
            // 성문 위에서 내려온 조각도 길을 막는 동안 성문 파괴병의 공격 대상이다.
            PlacedStructure nearest = null;
            float distance = float.PositiveInfinity;
            foreach (PlacedStructure structure in world.Structures)
            {
                if (structure == null || structure.Health == null || structure.Health.IsDead) continue;
                BuildPlacement placement = structure.Placement;
                if (placement.Level != 0 || placement.Definition.Kind == BuildPieceKind.Gate) continue;
                bool onGateSite = false;
                for (int x = 0; x < placement.Size.x; x++)
                    for (int z = 0; z < placement.Size.y; z++)
                        onGateSite |= world.Layout.IsGateCell(placement.Cell + new Vector2Int(x, z));
                if (!onGateSite) continue;
                float candidate = (structure.transform.position - brain.transform.position).sqrMagnitude;
                if (candidate >= distance) continue;
                distance = candidate; nearest = structure;
            }
            return nearest;
        }

        // 성문 바깥쪽 앞. 한 점에 몰리지 않도록 유닛마다 옆으로 조금씩 벌린다.
        Vector3 GateFront(SiegeAttackerBrain brain)
        {
            ConstructionWorld world = brain.World;
            Vector2Int outward = brain.Outward;
            SiegeSettings settings = brain.Settings;
            Vector3 forward = brain.OutwardWorld;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            float depth = gate.Placement.Size.y * world.Grid.CellSize * Mathf.Abs(outward.y)
                + gate.Placement.Size.x * world.Grid.CellSize * Mathf.Abs(outward.x);
            float spread = ((brain.transform.GetSiblingIndex() & 7) / 7f - 0.5f) * settings.GateSpread;
            Vector3 point = gate.transform.position + forward * (depth * 0.5f + settings.GateStandOffset) + side * spread;
            return NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : point;
        }

        bool GateInReach(SiegeAttackerBrain brain)
        {
            if (gate == null || gate.Health == null || gate.Health.IsDead || gateBodies == null) return false;
            CharacterActor actor = brain.Actor;
            float range = actor.Stats.GetValue(StatType.AttackRange);
            Vector3 origin = actor.AimPoint;
            foreach (Collider body in gateBodies)
                if (body != null && body.enabled
                    && (body.ClosestPoint(origin) - origin).sqrMagnitude <= range * range) return true;
            return false;
        }

        internal void StrikeGate(SiegeAttackerBrain brain)
        {
            if (!GateInReach(brain)) return;
            UnitCombatAI ai = brain.Ai;
            CharacterActor actor = brain.Actor;
            if (ai.Directive == UnitDirective.Move) ai.SetDirective(UnitDirective.Hold);
            Vector3 toward = gate.transform.position - brain.transform.position;
            brain.Face(toward);
            // 유닛 공격과 같은 공격 속도·선딜레이 신호를 쓴다. 성문에는 방어력이 없다.
            if (!actor.TryAttack()) return;
            gate.ReceiveDamage(BossUnit.StructureDamage(actor, DamageRules.Calculate(actor.Stats.GetValue(StatType.Attack), 0f,
                actor.Profile.MinimumDamage)));
        }

        // ── 대포(SIEGE-02) ──────────────────────────────────────

        /// <summary>걸어서 닿는 가장 가까운 대포로 간다. 그런 대포가 없으면 false.</summary>
        internal bool DecideCannon(SiegeAttackerBrain brain)
        {
            ConstructionWorld world = brain.World;
            UnitCombatAI ai = brain.Ai;
            Vector3 here = brain.transform.position;
            // 성벽 위에 올라온 적만 대포를 찾는다. 성 밖 땅의 적까지 매번 길을 찾지 않게 한다.
            if (world == null || here.y - world.transform.position.y < SiegeAttackerBrain.WallTopMinimumHeight) return false;
            PlacedSiegeWeapon best = null;
            Vector3 bestPoint = default;
            float nearest = float.PositiveInfinity;
            foreach (PlacedSiegeWeapon weapon in world.Weapons)
            {
                if (weapon == null || weapon.IsRemoved || weapon.Health == null || weapon.Health.IsDead) continue;
                float distance = (weapon.transform.position - here).sqrMagnitude;
                if (distance >= nearest || !TryCannonStand(brain, weapon, out Vector3 point)) continue;
                nearest = distance;
                best = weapon;
                bestPoint = point;
            }
            if (best == null) return false;
            if (brain.CurrentMode != SiegeAttackerBrain.Mode.ToCannon || cannon != best)
            {
                brain.Climber.Leave(brain);
                gate = null;
                brain.WallBreaker?.Clear();
                cannon = best;
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToCannon;
                if (!CannonInReach(brain)) ai.SetDirective(UnitDirective.Move, bestPoint);
                else if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
            }
            else if (!CannonInReach(brain) && ai.Directive != UnitDirective.Move)
                ai.SetDirective(UnitDirective.Move, bestPoint);
            return true;
        }

        // 대포 옆 길찾기 지점. 지금 자리에서 끝까지 이어지는 길이 있어야 한다.
        static bool TryCannonStand(SiegeAttackerBrain brain, PlacedSiegeWeapon weapon, out Vector3 point)
        {
            point = default;
            NavMeshPath path = brain.Path;
            if (!NavMesh.SamplePosition(weapon.transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return false;
            if (!brain.Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            point = hit.position;
            return true;
        }

        bool CannonInReach(SiegeAttackerBrain brain) => cannon != null && !cannon.IsRemoved && cannon.Definition != null
            && SiegeWeaponStrikeRules.InReach(brain.transform.position, cannon.transform.position, cannon.Definition.Size,
                brain.Actor.Stats.GetValue(StatType.AttackRange));

        internal void StrikeCannon(SiegeAttackerBrain brain)
        {
            if (!CannonInReach(brain)) return;
            UnitCombatAI ai = brain.Ai;
            CharacterActor actor = brain.Actor;
            if (ai.Directive == UnitDirective.Move) ai.SetDirective(UnitDirective.Hold);
            brain.Face(cannon.transform.position - brain.transform.position);
            // 성문과 같은 공격 속도·선딜레이 신호를 쓴다. 대포에는 방어력이 없다.
            if (!actor.TryAttack()) return;
            cannon.ReceiveDamage(BossUnit.StructureDamage(actor, DamageRules.Calculate(actor.Stats.GetValue(StatType.Attack), 0f,
                actor.Profile.MinimumDamage)));
        }
    }
}

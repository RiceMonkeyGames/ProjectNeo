using System.Collections;
using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Siege;
using ProjectNeo.Squads;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투 종료 시 유닛·투사체·대포 정지와 다음 준비 단계의 복원을 담당하는 협력자(<see cref="GameBattleController"/> 소유).
    /// </summary>
    internal sealed class BattleFreezeController
    {
        readonly Dictionary<Behaviour, bool> frozen = new Dictionary<Behaviour, bool>();
        readonly List<Behaviour> freezeOrder = new List<Behaviour>();

        public bool HasFrozen => frozen.Count > 0;

        public void FreezeBattle(Scene scene, IReadOnlyList<SiegeAttacker> enemies, CharacterActor player,
            SquadCommandCenter commander, IReadOnlyList<SiegeLadder> ladders, ConstructionWorld world)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                SiegeAttacker enemy = enemies[i];
                if (enemy != null) { enemy.enabled = false; FreezeActor(enemy.GetComponent<CharacterActor>(), false); }
            }
            FreezeActor(player, true);
            foreach (var squad in commander.Squads)
                foreach (UnitCombatAI member in squad.Members) if (member != null) FreezeActor(member.Actor, true);
            for (int i = 0; i < ladders.Count; i++)
                if (ladders[i] != null) ladders[i].enabled = false;
            foreach (CombatProjectile shot in Object.FindObjectsByType<CombatProjectile>())
                if (shot.gameObject.scene == scene) { shot.enabled = false; Object.Destroy(shot.gameObject); }
            SetCannonsArmed(world, false);
            // 결과가 난 뒤 날아가던 포탄이 피해를 주지 않게 터뜨리지 않고 없앤다.
            for (int i = CannonShell.Active.Count - 1; i >= 0; i--)
            {
                CannonShell shell = CannonShell.Active[i];
                if (shell != null && shell.gameObject.scene == scene) { shell.enabled = false; Object.Destroy(shell.gameObject); }
            }
            // 켜진 전투 효과도 거둔다. 만들어 둔 오브젝트는 다음 전투에 다시 쓴다(ART-10).
            ProjectNeo.Vfx.VfxPoolDirector.ReturnAllIfPresent();
        }

        /// <summary>성 위 대포를 전투 중에만 자동 사격하게 한다(SIEGE-02).</summary>
        public static void SetCannonsArmed(ConstructionWorld world, bool armed)
        {
            if (world == null) return;
            foreach (PlacedSiegeWeapon weapon in world.Weapons)
                if (weapon != null)
                    foreach (CannonModule cannon in weapon.GetComponentsInChildren<CannonModule>())
                        // 다 짓지 못한 무기는 쏘지 않는다(SIEGE-08).
                        cannon.SetArmed(armed && !weapon.IsUnfinished);
        }

        public IEnumerator RestoreWhenReady(ConstructionWorld world, GameFlow flow)
        {
            while (world.IsRebuilding || world.RebuildPending) yield return null;
            if (flow.Phase != GamePhase.Preparation) yield break;
            for (int i = 0; i < freezeOrder.Count; i++)
            {
                Behaviour component = freezeOrder[i];
                if (component == null) continue;
                var actor = component.GetComponent<CharacterActor>();
                if (actor != null && actor.Health != null && !actor.Health.IsDead) component.enabled = frozen[component];
            }
            frozen.Clear();
            freezeOrder.Clear();
        }

        void Freeze(Behaviour component)
        {
            if (component == null || frozen.ContainsKey(component)) return;
            frozen.Add(component, component.enabled);
            freezeOrder.Add(component);
            component.enabled = false;
        }

        void FreezeActor(CharacterActor actor, bool restore)
        {
            if (actor == null) return;
            var agent = actor.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; }
            if (restore)
            {
                Freeze(actor);
                Freeze(actor.GetComponent<UnitCombatAI>());
                Freeze(agent);
                Freeze(actor.GetComponent<UnitFallController>());
            }
            else
            {
                actor.enabled = false;
                var ai = actor.GetComponent<UnitCombatAI>(); if (ai != null) ai.enabled = false;
                if (agent != null) agent.enabled = false;
                var falling = actor.GetComponent<UnitFallController>(); if (falling != null) falling.enabled = false;
            }
        }
    }
}

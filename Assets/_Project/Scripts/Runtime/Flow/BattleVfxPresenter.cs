using System;
using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Siege;
using ProjectNeo.Vfx;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투 신호를 듣고 효과를 띄운다(ART-10). 전투 오브젝트에 실행 중에 붙는다(씬·프리팹을 바꾸지 않는다).
    /// 규칙 쪽은 이 컴포넌트를 모른다. 효과는 <see cref="VfxPoolDirector"/>가 미리 만들어 둔 것을 돌려 쓴다.
    /// 맞음 효과 기준(2026-12-09 결정): 방패로 막거나 패리하면 불꽃, 피해가 들어가면 작은 피.
    /// 맞은 위치는 신호에 없으므로 맞은 유닛 가슴 높이에서 때린 쪽을 향한 몸 표면으로 추정한다.
    /// </summary>
    public sealed class BattleVfxPresenter : MonoBehaviour
    {
        const float ActorScanSeconds = 0.25f;
        const float FallbackHeight = 1.8f;
        const float FallbackRadius = 0.35f;

        sealed class ActorHooks
        {
            public Action<CharacterActor> Hit;
            public Action Staggered;
        }

        BattleVfxCueSet cues;
        PlayerGuard guard;
        GameConsumables consumables;
        CharacterActor player;
        ConstructionWorld world;
        readonly Dictionary<CharacterActor, ActorHooks> hooked = new Dictionary<CharacterActor, ActorHooks>();
        readonly List<CharacterActor> gone = new List<CharacterActor>();
        // 대포 → 지난 프레임에 장전이 끝나 있었는지. 장전 중 → 준비됨으로 바뀌는 순간 불꽃을 낸다.
        readonly Dictionary<CannonModule, bool> cannons = new Dictionary<CannonModule, bool>();
        readonly List<CannonModule> cannonKeys = new List<CannonModule>();
        readonly List<CannonModule> goneCannons = new List<CannonModule>();
        readonly List<CannonModule> cannonBuffer = new List<CannonModule>();
        float nextScanAt;

        public BattleVfxCueSet Cues => cues;
        /// <summary>지금 신호를 듣고 있는 유닛 수(검증용).</summary>
        public int HookedActorCount => hooked.Count;
        /// <summary>지금 발사 신호를 듣고 있는 대포 수(검증용).</summary>
        public int HookedCannonCount => cannons.Count;

        public void Configure(BattleVfxCueSet cueSet, CharacterActor playerActor, PlayerGuard playerGuard, GameConsumables playerConsumables,
            ConstructionWorld constructionWorld)
        {
            Unhook();
            cues = cueSet;
            player = playerActor;
            guard = playerGuard;
            consumables = playerConsumables;
            world = constructionWorld;
            if (cues == null) return;
            if (guard != null) guard.Blocked += OnBlocked;
            if (consumables != null) consumables.Used += OnConsumableUsed;
            if (world != null) world.PieceCollapsing += OnPieceCollapsing;
            Prewarm();
            ScanActors();
        }

        void OnDestroy() => Unhook();

        void Update()
        {
            if (cues == null) return;
            if (Time.time >= nextScanAt) ScanActors();
            WatchCannonReload();
        }

        /// <summary>전투 중인 대포의 장전이 끝나는 순간 포구에서 불꽃을 한 번 낸다. 전투가 시작될 때 이미 장전된 대포는 내지 않는다.</summary>
        void WatchCannonReload()
        {
            if (cannons.Count == 0) return;
            cannonKeys.Clear();
            cannonKeys.AddRange(cannons.Keys);
            foreach (CannonModule cannon in cannonKeys)
            {
                if (cannon == null) continue;
                bool ready = cannon.Armed && cannon.IsInstalled && cannon.Reload.IsReady;
                bool wasReady = cannons[cannon];
                cannons[cannon] = ready || !cannon.Armed;
                if (ready && !wasReady && cues.CannonReady != null)
                    VfxPoolDirector.Instance.Spawn(cues.CannonReady, cannon.Muzzle, cannon.transform.rotation, cannon);
            }
        }

        /// <summary>새로 나온 유닛의 신호를 듣고, 사라진 유닛은 목록에서 뺀다.</summary>
        public void ScanActors()
        {
            nextScanAt = Time.time + ActorScanSeconds;
            if (cues == null) return;
            IReadOnlyList<CharacterActor> actors = CharacterActor.ActiveActors;
            for (int i = 0; i < actors.Count; i++)
            {
                CharacterActor actor = actors[i];
                if (actor != null && !hooked.ContainsKey(actor)) Hook(actor);
            }
            foreach (CharacterActor actor in hooked.Keys) if (actor == null) gone.Add(actor);
            foreach (CharacterActor actor in gone) hooked.Remove(actor);
            gone.Clear();
            ScanCannons();
        }

        /// <summary>준비 단계에 새로 놓은 대포의 발사 신호를 듣고, 치운 대포는 목록에서 뺀다.</summary>
        void ScanCannons()
        {
            if (world == null) return;
            foreach (PlacedSiegeWeapon weapon in world.Weapons)
            {
                if (weapon == null) continue;
                weapon.GetComponentsInChildren(true, cannonBuffer);
                foreach (CannonModule cannon in cannonBuffer)
                {
                    if (cannon == null || cannons.ContainsKey(cannon)) continue;
                    // 처음 볼 때는 준비된 것으로 둔다. 전투 시작의 '장전된 채 시작'에는 불꽃을 내지 않는다.
                    cannons.Add(cannon, true);
                    cannon.Fired += OnCannonFired;
                }
            }
            cannonBuffer.Clear();
            foreach (CannonModule cannon in cannons.Keys) if (cannon == null) goneCannons.Add(cannon);
            foreach (CannonModule cannon in goneCannons) cannons.Remove(cannon);
            goneCannons.Clear();
        }

        void Hook(CharacterActor actor)
        {
            var hooks = new ActorHooks
            {
                Hit = attacker => OnHit(actor, attacker),
                Staggered = () => OnStaggered(actor),
            };
            actor.HitReceivedFrom += hooks.Hit;
            actor.Staggered += hooks.Staggered;
            hooked.Add(actor, hooks);
        }

        void Unhook()
        {
            foreach (KeyValuePair<CharacterActor, ActorHooks> pair in hooked)
            {
                if (pair.Key == null) continue;
                pair.Key.HitReceivedFrom -= pair.Value.Hit;
                pair.Key.Staggered -= pair.Value.Staggered;
            }
            hooked.Clear();
            foreach (CannonModule cannon in cannons.Keys) if (cannon != null) cannon.Fired -= OnCannonFired;
            cannons.Clear();
            if (guard != null) guard.Blocked -= OnBlocked;
            if (consumables != null) consumables.Used -= OnConsumableUsed;
            if (world != null) world.PieceCollapsing -= OnPieceCollapsing;
        }

        void Prewarm()
        {
            VfxPoolDirector director = VfxPoolDirector.Instance;
            director.Prewarm(cues.BlockSpark);
            director.Prewarm(cues.FleshHit);
            director.Prewarm(cues.Stagger);
            director.Prewarm(cues.Heal);
            director.Prewarm(cues.CannonMuzzle);
            director.Prewarm(cues.CannonReady);
            director.Prewarm(cues.ShellExplosion);
            director.Prewarm(cues.WallCollapse);
            director.Prewarm(cues.CollapseDust);
            director.Prewarm(cues.GateBreak);
        }

        // ---------- 신호 ----------

        void OnHit(CharacterActor victim, CharacterActor attacker)
        {
            if (victim == null || cues.FleshHit == null) return;
            Vector3 point = SurfacePoint(victim, attacker, out Quaternion facing);
            VfxPoolDirector.Instance.Spawn(cues.FleshHit, point, facing, victim);
        }

        void OnBlocked(CharacterActor attacker)
        {
            if (player == null || cues.BlockSpark == null) return;
            Vector3 point = SurfacePoint(player, attacker, out Quaternion facing);
            VfxPoolDirector.Instance.Spawn(cues.BlockSpark, point, facing, player);
        }

        void OnStaggered(CharacterActor actor)
        {
            if (actor == null || cues.Stagger == null) return;
            Vector3 point = actor.transform.position + Vector3.up * (HeightOf(actor) + cues.OverheadOffset);
            VfxPoolDirector.Instance.Spawn(cues.Stagger, point, Quaternion.identity, actor, actor.transform);
        }

        void OnConsumableUsed(ItemDefinition item, float healed)
        {
            if (player == null || cues.Heal == null || healed <= 0f) return;
            VfxPoolDirector.Instance.Spawn(cues.Heal, player.transform.position, Quaternion.identity, player, player.transform);
        }

        void OnCannonFired(CannonModule cannon, CannonShell shell)
        {
            if (cannon == null) return;
            if (cues.CannonMuzzle != null)
            {
                Vector3 direction = shell != null && shell.Velocity.sqrMagnitude > 0.0001f ? shell.Velocity : cannon.transform.forward;
                VfxPoolDirector.Instance.Spawn(cues.CannonMuzzle, cannon.Muzzle, Quaternion.LookRotation(direction, Vector3.up));
            }
            // 포탄마다 한 번만 듣고, 터지면 바로 끊는다. 전투가 끝나 터지지 않고 지워진 포탄은 다시 부르지 않는다.
            if (shell != null && cues.ShellExplosion != null) shell.Exploded += OnShellExploded;
        }

        void OnShellExploded(CannonShell shell, Vector3 point)
        {
            if (shell != null) shell.Exploded -= OnShellExploded;
            if (cues == null || cues.ShellExplosion == null) return;
            VfxPoolDirector.Instance.Spawn(cues.ShellExplosion, point, Quaternion.identity);
        }

        /// <summary>성벽·탑이 무너지면 돌 파편과 먼지, 성문이 부서지면 나무 파편과 먼지를 그 자리에 낸다.</summary>
        void OnPieceCollapsing(PlacedStructure piece)
        {
            if (piece == null || cues == null) return;
            Vector3 center = CenterOf(piece, out float floor);
            bool gate = piece.Placement != null && piece.Placement.Definition != null
                && piece.Placement.Definition.Kind == BuildPieceKind.Gate;
            VfxCueDefinition debris = gate ? cues.GateBreak : cues.WallCollapse;
            VfxPoolDirector director = VfxPoolDirector.Instance;
            if (debris != null) director.Spawn(debris, center, Quaternion.identity);
            if (cues.CollapseDust != null) director.Spawn(cues.CollapseDust, new Vector3(center.x, floor, center.z), Quaternion.identity);
        }

        /// <summary>조각 충돌체를 합친 상자의 중심과 바닥 높이. 충돌체가 없으면 조각 위치.</summary>
        static Vector3 CenterOf(PlacedStructure piece, out float floor)
        {
            bool any = false;
            Bounds bounds = default;
            foreach (Collider body in piece.Bodies)
            {
                if (body == null) continue;
                if (!any) { bounds = body.bounds; any = true; }
                else bounds.Encapsulate(body.bounds);
            }
            if (!any || bounds.size.sqrMagnitude < 0.0001f)
            {
                floor = piece.transform.position.y;
                return piece.transform.position;
            }
            floor = bounds.min.y;
            return bounds.center;
        }

        // ---------- 위치 추정 ----------

        /// <summary>
        /// 맞은 유닛 가슴 높이에서 때린 쪽을 향한 몸 표면의 점. 때린 쪽이 없으면(대포 폭발 등) 몸 중심 높이.
        /// facing은 효과가 때린 쪽을 바라보게 하는 회전이다.
        /// </summary>
        Vector3 SurfacePoint(CharacterActor victim, CharacterActor attacker, out Quaternion facing)
        {
            Vector3 origin = victim.transform.position;
            Vector3 chest = origin + Vector3.up * (HeightOf(victim) * cues.ChestHeightFraction);
            Vector3 toward = attacker != null ? attacker.transform.position - origin : victim.transform.forward;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.0001f) toward = victim.transform.forward;
            toward.Normalize();
            facing = Quaternion.LookRotation(toward, Vector3.up);
            if (attacker == null) return chest;
            return chest + toward * (RadiusOf(victim) + cues.SurfaceOffset);
        }

        static float HeightOf(CharacterActor actor) =>
            actor.Profile != null && actor.Profile.Height > 0f ? actor.Profile.Height : FallbackHeight;

        static float RadiusOf(CharacterActor actor) =>
            actor.Profile != null && actor.Profile.Radius > 0f ? actor.Profile.Radius : FallbackRadius;
    }
}

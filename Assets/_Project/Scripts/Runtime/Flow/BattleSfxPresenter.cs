using System;
using System.Collections.Generic;
using ProjectNeo.Audio;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Morale;
using ProjectNeo.Siege;
using ProjectNeo.Skills;
using ProjectNeo.Squads;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투·공성·분대·사기 신호를 듣고 효과음을 낸다(AUDIO-02). 전투 오브젝트에 실행 중에 붙는다(씬·프리팹을 바꾸지 않는다).
    /// 규칙 쪽은 이 컴포넌트를 모른다. 소리 겹침은 소리 정의의 대기 시간·동시 재생 상한과 <see cref="AudioDirector"/>의 자리 나누기가 막는다.
    /// 신호에 위치가 없으면 유닛·조각 위치에서 낸다. <see cref="BattleVfxPresenter"/>와 같은 방식으로 새 유닛·대포·사다리·조각을 주기적으로 찾는다.
    /// </summary>
    public sealed class BattleSfxPresenter : MonoBehaviour
    {
        const float ScanSeconds = 0.25f;
        const float LowHealthRatio = 0.3f;
        const float LowHealthRearmRatio = 0.4f;

        sealed class ActorHooks
        {
            public Action AttackStarted;
            public Action<CharacterActor> Hit;
            public Action Died;
            public Action Staggered;
            public Action Bounced;
        }

        sealed class LadderHooks
        {
            public SiegeLadderState State;
            public Action Raise;
            public Action Settle;
            public Action<bool> Topple;
            public Action Dislodge;
        }

        sealed class PieceHooks
        {
            public Health Health;
            public Action Changed;
            public float Last;
        }

        CharacterActor player;
        PlayerGuard guard;
        GameConsumables consumables;
        PlayerBow bow;
        ConstructionWorld world;
        SquadCommandCenter squads;
        GameSquadMorale morale;
        SquadCommander commander;

        readonly Dictionary<CharacterActor, ActorHooks> actors = new Dictionary<CharacterActor, ActorHooks>();
        readonly Dictionary<SiegeLadder, LadderHooks> ladders = new Dictionary<SiegeLadder, LadderHooks>();
        readonly Dictionary<PlacedStructure, PieceHooks> pieces = new Dictionary<PlacedStructure, PieceHooks>();
        readonly Dictionary<SkillCaster, Action<SkillCastInfo>> casters = new Dictionary<SkillCaster, Action<SkillCastInfo>>();
        // 대포 → 지난 프레임에 장전이 끝나 있었는지.
        readonly Dictionary<CannonModule, bool> cannons = new Dictionary<CannonModule, bool>();
        readonly List<CannonModule> cannonKeys = new List<CannonModule>();
        readonly List<CannonModule> cannonBuffer = new List<CannonModule>();
        readonly List<SquadOrderKind> lastOrders = new List<SquadOrderKind>();
        readonly List<CharacterActor> goneActors = new List<CharacterActor>();
        readonly List<SiegeLadder> goneLadders = new List<SiegeLadder>();
        readonly List<PlacedStructure> gonePieces = new List<PlacedStructure>();
        readonly List<SkillCaster> goneCasters = new List<SkillCaster>();
        readonly List<CannonModule> goneCannons = new List<CannonModule>();
        float nextScanAt;
        float playerLast = -1f;
        bool lowHealthArmed = true;
        bool wasDrawing;
        bool configured;

        public int HookedActorCount => actors.Count;
        public int HookedLadderCount => ladders.Count;
        public int HookedPieceCount => pieces.Count;

        public void Configure(CharacterActor playerActor, PlayerGuard playerGuard, GameConsumables playerConsumables, PlayerBow playerBow,
            ConstructionWorld constructionWorld, SquadCommandCenter squadCenter, GameSquadMorale squadMorale)
        {
            Unhook();
            player = playerActor;
            guard = playerGuard;
            consumables = playerConsumables;
            bow = playerBow;
            world = constructionWorld;
            squads = squadCenter;
            morale = squadMorale;
            configured = true;

            if (guard != null) guard.Blocked += OnBlocked;
            if (consumables != null) consumables.Used += OnConsumableUsed;
            if (world != null)
            {
                world.PieceCollapsing += OnPieceCollapsing;
                world.GateHeldOpenChanged += OnGateHeldOpenChanged;
                world.GateRepaired += OnGateRepaired;
                world.PieceDismantling += OnPieceDismantling;
            }
            if (morale != null)
            {
                morale.SquadBreakingPoint += OnBreakingPoint;
                morale.SquadRouted += OnRouted;
            }
            if (player != null && player.Health != null)
            {
                player.Health.Changed += OnPlayerHealthChanged;
                playerLast = player.Health.Current;
            }
            CombatProjectile.Launched += OnProjectileLaunched;
            CombatProjectile.Impacted += OnProjectileImpacted;
            HookCommander();
            Scan();
        }

        void OnDestroy() => Unhook();

        void Update()
        {
            if (!configured) return;
            if (Time.time >= nextScanAt) Scan();
            WatchCannonReload();
            WatchPlayerDraw();
            // 분대 중심은 Awake 뒤에 지휘관을 만들 수 있어 늦게 잇는다.
            if (squads != null && commander != squads.Commander) HookCommander();
        }

        // ---------- 찾기 ----------

        /// <summary>새로 나온 유닛·사다리·조각·대포·시전자의 신호를 듣고, 사라진 것은 목록에서 뺀다.</summary>
        public void Scan()
        {
            nextScanAt = Time.time + ScanSeconds;
            ScanActors();
            ScanCasters();
            ScanLadders();
            ScanPieces();
            ScanCannons();
        }

        void ScanActors()
        {
            IReadOnlyList<CharacterActor> active = CharacterActor.ActiveActors;
            for (int i = 0; i < active.Count; i++)
            {
                CharacterActor actor = active[i];
                if (actor == null || actors.ContainsKey(actor)) continue;
                var hooks = new ActorHooks
                {
                    AttackStarted = () => OnAttackStarted(actor),
                    Hit = attacker => OnHit(actor),
                    Died = () => PlayAt(SfxCue.UnitDeath, actor),
                    Staggered = () => PlayAt(SfxCue.Stagger, actor),
                    Bounced = () => PlayAt(SfxCue.SwingBounce, actor),
                };
                actor.AttackStarted += hooks.AttackStarted;
                actor.HitReceivedFrom += hooks.Hit;
                actor.Died += hooks.Died;
                actor.Staggered += hooks.Staggered;
                actor.SwingBounced += hooks.Bounced;
                actors.Add(actor, hooks);
            }
            foreach (CharacterActor actor in actors.Keys) if (actor == null) goneActors.Add(actor);
            foreach (CharacterActor actor in goneActors) actors.Remove(actor);
            goneActors.Clear();
        }

        void ScanCasters()
        {
            IReadOnlyList<SkillCaster> active = SkillCaster.ActiveCasters;
            for (int i = 0; i < active.Count; i++)
            {
                SkillCaster caster = active[i];
                if (caster == null || casters.ContainsKey(caster)) continue;
                Action<SkillCastInfo> handler = OnSkillCast;
                caster.Cast += handler;
                casters.Add(caster, handler);
            }
            foreach (SkillCaster caster in casters.Keys) if (caster == null) goneCasters.Add(caster);
            foreach (SkillCaster caster in goneCasters) casters.Remove(caster);
            goneCasters.Clear();
        }

        void ScanLadders()
        {
            IReadOnlyList<SiegeLadder> active = SiegeLadder.Active;
            for (int i = 0; i < active.Count; i++)
            {
                SiegeLadder ladder = active[i];
                if (ladder == null || ladder.State == null) continue;
                if (ladders.TryGetValue(ladder, out LadderHooks known))
                {
                    if (known.State == ladder.State) continue;
                    UnhookLadder(known);
                    ladders.Remove(ladder);
                }
                var hooks = new LadderHooks
                {
                    State = ladder.State,
                    Raise = () => PlayAt(SfxCue.LadderRaise, ladder.transform.position),
                    Settle = () => PlayAt(SfxCue.LadderSettle, ladder.transform.position),
                    Topple = _ => PlayAt(SfxCue.LadderTopple, ladder.transform.position),
                    Dislodge = () => PlayAt(SfxCue.ClimberDislodged, ladder.transform.position),
                };
                hooks.State.RaiseStarted += hooks.Raise;
                hooks.State.Settled += hooks.Settle;
                hooks.State.Toppled += hooks.Topple;
                hooks.State.ClimberDislodged += hooks.Dislodge;
                ladders.Add(ladder, hooks);
            }
            foreach (SiegeLadder ladder in ladders.Keys) if (ladder == null) goneLadders.Add(ladder);
            foreach (SiegeLadder ladder in goneLadders)
            {
                UnhookLadder(ladders[ladder]);
                ladders.Remove(ladder);
            }
            goneLadders.Clear();
        }

        void ScanPieces()
        {
            if (world == null) return;
            foreach (PlacedStructure piece in world.Structures)
            {
                if (piece == null || piece.Health == null) continue;
                if (pieces.TryGetValue(piece, out PieceHooks known))
                {
                    if (known.Health == piece.Health) continue;
                    known.Health.Changed -= known.Changed;
                    pieces.Remove(piece);
                }
                var hooks = new PieceHooks { Health = piece.Health, Last = piece.Health.Current };
                hooks.Changed = () => OnPieceHealthChanged(piece, hooks);
                hooks.Health.Changed += hooks.Changed;
                pieces.Add(piece, hooks);
            }
            foreach (KeyValuePair<PlacedStructure, PieceHooks> pair in pieces)
                if (pair.Key == null || pair.Key.Health != pair.Value.Health) gonePieces.Add(pair.Key);
            foreach (PlacedStructure piece in gonePieces)
            {
                PieceHooks hooks = pieces[piece];
                if (hooks.Health != null) hooks.Health.Changed -= hooks.Changed;
                pieces.Remove(piece);
            }
            gonePieces.Clear();
        }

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
                    // 처음 볼 때는 준비된 것으로 둔다. 장전된 채 시작하는 전투에는 소리를 내지 않는다.
                    cannons.Add(cannon, true);
                    cannon.Fired += OnCannonFired;
                }
            }
            cannonBuffer.Clear();
            foreach (CannonModule cannon in cannons.Keys) if (cannon == null) goneCannons.Add(cannon);
            foreach (CannonModule cannon in goneCannons) cannons.Remove(cannon);
            goneCannons.Clear();
        }

        void HookCommander()
        {
            if (commander != null)
            {
                commander.SelectionChanged -= OnSelectionChanged;
                commander.OrderChanged -= OnOrderChanged;
                commander.FormationChanged -= OnFormationChanged;
            }
            commander = squads != null ? squads.Commander : null;
            lastOrders.Clear();
            if (commander == null) return;
            for (int i = 0; i < commander.SquadCount; i++) lastOrders.Add(commander.OrderOf(i).Kind);
            commander.SelectionChanged += OnSelectionChanged;
            commander.OrderChanged += OnOrderChanged;
            commander.FormationChanged += OnFormationChanged;
        }

        // ---------- 끊기 ----------

        void Unhook()
        {
            foreach (KeyValuePair<CharacterActor, ActorHooks> pair in actors)
            {
                if (pair.Key == null) continue;
                pair.Key.AttackStarted -= pair.Value.AttackStarted;
                pair.Key.HitReceivedFrom -= pair.Value.Hit;
                pair.Key.Died -= pair.Value.Died;
                pair.Key.Staggered -= pair.Value.Staggered;
                pair.Key.SwingBounced -= pair.Value.Bounced;
            }
            actors.Clear();
            foreach (KeyValuePair<SkillCaster, Action<SkillCastInfo>> pair in casters)
                if (pair.Key != null) pair.Key.Cast -= pair.Value;
            casters.Clear();
            foreach (LadderHooks hooks in ladders.Values) UnhookLadder(hooks);
            ladders.Clear();
            foreach (PieceHooks hooks in pieces.Values) if (hooks.Health != null) hooks.Health.Changed -= hooks.Changed;
            pieces.Clear();
            foreach (CannonModule cannon in cannons.Keys) if (cannon != null) cannon.Fired -= OnCannonFired;
            cannons.Clear();

            if (guard != null) guard.Blocked -= OnBlocked;
            if (consumables != null) consumables.Used -= OnConsumableUsed;
            if (world != null)
            {
                world.PieceCollapsing -= OnPieceCollapsing;
                world.GateHeldOpenChanged -= OnGateHeldOpenChanged;
                world.GateRepaired -= OnGateRepaired;
                world.PieceDismantling -= OnPieceDismantling;
            }
            if (morale != null)
            {
                morale.SquadBreakingPoint -= OnBreakingPoint;
                morale.SquadRouted -= OnRouted;
            }
            if (player != null && player.Health != null) player.Health.Changed -= OnPlayerHealthChanged;
            if (commander != null)
            {
                commander.SelectionChanged -= OnSelectionChanged;
                commander.OrderChanged -= OnOrderChanged;
                commander.FormationChanged -= OnFormationChanged;
                commander = null;
            }
            CombatProjectile.Launched -= OnProjectileLaunched;
            CombatProjectile.Impacted -= OnProjectileImpacted;
            configured = false;
        }

        static void UnhookLadder(LadderHooks hooks)
        {
            if (hooks?.State == null) return;
            hooks.State.RaiseStarted -= hooks.Raise;
            hooks.State.Settled -= hooks.Settle;
            hooks.State.Toppled -= hooks.Topple;
            hooks.State.ClimberDislodged -= hooks.Dislodge;
        }

        // ---------- 전투 ----------

        void OnAttackStarted(CharacterActor actor)
        {
            if (actor == null || actor.Profile == null) return;
            if (actor.Profile.AttackKind == AttackKind.Melee) PlayAt(SfxCue.MeleeSwing, actor);
            // 플레이어 활은 시위를 당기는 순간(WatchPlayerDraw)에 낸다. 이 신호는 놓을 때 온다.
            else if (actor != player) PlayAt(SfxCue.BowDraw, actor);
        }

        void OnHit(CharacterActor victim)
        {
            if (victim == null) return;
            PlayAt(SfxCue.HitFlesh, victim);
        }

        void OnBlocked(CharacterActor attacker)
        {
            if (player != null) PlayAt(SfxCue.Block, player);
        }

        void OnConsumableUsed(ItemDefinition item, float healed)
        {
            if (player != null) PlayAt(SfxCue.PotionDrink, player);
        }

        void OnPlayerHealthChanged()
        {
            if (player == null || player.Health == null) return;
            Health health = player.Health;
            float current = health.Current;
            if (current < playerLast - 0.001f && !health.IsDead) Sfx.Play(SfxCue.PlayerHurt);
            playerLast = current;
            float ratio = health.Maximum > 0f ? current / health.Maximum : 1f;
            if (health.IsDead) return;
            if (lowHealthArmed && ratio <= LowHealthRatio)
            {
                lowHealthArmed = false;
                Sfx.Play(SfxCue.LowHealthWarning);
            }
            else if (ratio >= LowHealthRearmRatio) lowHealthArmed = true;
        }

        void WatchPlayerDraw()
        {
            bool drawing = bow != null && bow.IsDrawing;
            if (drawing && !wasDrawing && player != null) PlayAt(SfxCue.BowDraw, player);
            wasDrawing = drawing;
        }

        void OnProjectileLaunched(CombatProjectile projectile)
        {
            if (projectile != null) Sfx.PlayAt(SfxCue.BowRelease, projectile.transform.position);
        }

        // 유닛에 맞은 소리는 HitReceivedFrom이 낸다. 여기서는 땅·성벽에 박힌 소리만 낸다.
        void OnProjectileImpacted(CombatProjectile projectile, Vector3 point, CharacterActor target)
        {
            if (target == null) Sfx.PlayAt(SfxCue.ArrowStick, point);
        }

        void OnSkillCast(SkillCastInfo info)
        {
            // 피해·경직이 있는 스킬은 무기 소리, 나머지(치유·버프·디버프·사기)는 마법 소리(AUDIO-04).
            bool stagger = HasEffect(info.Skill, SkillEffectKind.Stagger);
            bool physical = stagger || HasEffect(info.Skill, SkillEffectKind.Damage);
            if (info.Caster != null) PlayAt(physical ? SfxCue.SkillStrikeCast : SfxCue.SkillCast, info.Caster);
            if (info.AffectedCount <= 0) return;
            SfxCue impact = stagger ? SfxCue.SkillBashImpact : physical ? SfxCue.SkillStrikeImpact : SfxCue.SkillImpact;
            Sfx.PlayAt(impact, info.Center);
        }

        static bool HasEffect(SkillDefinition skill, SkillEffectKind kind)
        {
            if (skill == null) return false;
            foreach (SkillEffect effect in skill.Effects)
                if (effect.kind == kind) return true;
            return false;
        }

        // ---------- 공성·성 ----------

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
                if (ready && !wasReady) Sfx.PlayAt(SfxCue.CannonReady, cannon.Muzzle);
            }
        }

        void OnCannonFired(CannonModule cannon, CannonShell shell)
        {
            if (cannon == null) return;
            Sfx.PlayAt(SfxCue.CannonFire, cannon.Muzzle);
            // 포탄마다 한 번만 듣고, 터지면 바로 끊는다.
            if (shell != null) shell.Exploded += OnShellExploded;
        }

        void OnShellExploded(CannonShell shell, Vector3 point)
        {
            if (shell != null) shell.Exploded -= OnShellExploded;
            Sfx.PlayAt(SfxCue.ShellExplosion, point);
        }

        void OnPieceHealthChanged(PlacedStructure piece, PieceHooks hooks)
        {
            if (piece == null || hooks.Health == null) return;
            float current = hooks.Health.Current;
            bool damaged = current < hooks.Last - 0.001f;
            hooks.Last = current;
            // 무너지는 순간은 PieceCollapsing이 따로 낸다.
            if (!damaged || hooks.Health.IsDead) return;
            Sfx.PlayAt(IsGate(piece) ? SfxCue.GateHit : SfxCue.WallHit, piece.transform.position);
        }

        void OnPieceCollapsing(PlacedStructure piece)
        {
            if (piece == null) return;
            Sfx.PlayAt(IsGate(piece) ? SfxCue.GateBreak : SfxCue.WallCollapse, piece.transform.position);
        }

        void OnGateHeldOpenChanged(PlacedStructure gate, bool open)
        {
            if (gate != null) Sfx.PlayAt(open ? SfxCue.GateOpen : SfxCue.GateClose, gate.transform.position);
        }

        void OnGateRepaired(PlacedStructure gate)
        {
            if (gate != null) Sfx.PlayAt(SfxCue.GateRepair, gate.transform.position);
        }

        void OnPieceDismantling(PlacedStructure piece)
        {
            if (piece != null) Sfx.PlayAt(SfxCue.BuildDemolish, piece.transform.position);
        }

        static bool IsGate(PlacedStructure piece) => piece.Placement != null && piece.Placement.Definition != null
            && piece.Placement.Definition.Kind == BuildPieceKind.Gate;

        // ---------- 분대·사기 ----------

        void OnSelectionChanged() => Sfx.Play(SfxCue.SquadSelect);

        void OnFormationChanged(int squad) => Sfx.Play(SfxCue.FormationCycle);

        void OnOrderChanged(int squad, SquadOrder order)
        {
            while (lastOrders.Count < (commander != null ? commander.SquadCount : 0)) lastOrders.Add(SquadOrderKind.Hold);
            SquadOrderKind previous = squad >= 0 && squad < lastOrders.Count ? lastOrders[squad] : SquadOrderKind.Hold;
            if (squad >= 0 && squad < lastOrders.Count) lastOrders[squad] = order.Kind;
            // 이동하던 부대가 도착해 중지로 바뀐 것은 지시가 아니다.
            if (previous == SquadOrderKind.Move && order.Kind == SquadOrderKind.Hold && order.HasDestination) return;
            switch (order.Kind)
            {
                case SquadOrderKind.Move: Sfx.Play(SfxCue.OrderMove); break;
                case SquadOrderKind.Attack: Sfx.Play(SfxCue.OrderAttack); break;
                default: Sfx.Play(SfxCue.OrderHold); break;
            }
        }

        void OnBreakingPoint(BattleSquadMorale battle)
        {
            if (battle == null) return;
            if (battle.State == MoraleState.Awakened) Sfx.Play(SfxCue.MoraleAwaken);
            else if (battle.State == MoraleState.Collapsed) Sfx.Play(SfxCue.MoraleCollapse);
        }

        void OnRouted(BattleSquadMorale battle) => Sfx.Play(SfxCue.MoraleRout);

        // ---------- 도움 ----------

        static void PlayAt(SfxCue cue, CharacterActor actor)
        {
            if (actor != null) Sfx.PlayAt(cue, actor.transform.position + Vector3.up);
        }

        static void PlayAt(SfxCue cue, Vector3 position) => Sfx.PlayAt(cue, position);
    }
}

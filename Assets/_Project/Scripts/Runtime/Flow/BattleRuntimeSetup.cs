using ProjectNeo.Combat;
using ProjectNeo.Core;
using ProjectNeo.Meta;
using ProjectNeo.Squads;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// <see cref="GameBattleController"/>가 씬 파일을 수정하지 않고 실행 중에 붙이는 전투 보조 컴포넌트와 HUD를 초기화한다.
    /// </summary>
    internal static class BattleRuntimeSetup
    {
        public static void AttachComponents(GameBattleController owner, GameFlow flow,
            ConstructionWorld world, GameBattleSettings settings, SquadCommandCenter commander, CharacterActor player)
        {
            GameObject go = owner.gameObject;
            var phaseView = Object.FindAnyObjectByType<GamePhaseView>();
            var squadCards = Object.FindAnyObjectByType<PrepSquadCardsHud>();
            HudStyle style = squadCards != null ? squadCards.Style : null;
            var startFacilities = go.GetComponent<GameFacilities>();
            Run.RunConfig startConfig = startFacilities != null ? startFacilities.StartConfig : null;

            // 아군 부대 사기(B-8.2). 사기 설정이 있으면 씬 파일을 바꾸지 않고 실행 중에 붙인다. 단계 변화는 스스로 받는다.
            if (settings != null && settings.Morale != null && commander != null)
            {
                GameSquadMorale morale = go.AddComponent<GameSquadMorale>();
                morale.Configure(flow, commander, world, settings.Morale, settings.Outward, () => owner.RunLink.State,
                    new SeededRandom(System.Environment.TickCount));
                owner.SetMorale(morale);
            }
            // 준비 단계 성문 열기(PREP-05). 씬 파일을 바꾸지 않고 실행 중에 붙인다.
            if (world != null && settings != null)
            {
                GamePrepGate prepGate = go.AddComponent<GamePrepGate>();
                prepGate.Configure(world, phaseView, settings.Outward);
                owner.SetPrepGate(prepGate);
            }
            // 전투 중 소모품 사용(PREP-04). 씬 파일을 바꾸지 않고 실행 중에 붙인다.
            if (settings != null && player != null)
            {
                GameConsumables consumables = go.AddComponent<GameConsumables>();
                consumables.Configure(flow, settings, player, () => owner.RunLink.State);
                owner.SetConsumables(consumables);
            }
            // 퍽 창(META-09). Game.unity를 고치지 않고 실행 중에 붙인다. 퍽 트리는 새 런 설정(RunStart)에 있다.
            PerkTreeCatalog perkTrees = startConfig != null ? startConfig.PerkTrees : null;
            if (perkTrees != null)
            {
                GamePerkWindow perkWindow = go.AddComponent<GamePerkWindow>();
                perkWindow.Configure(phaseView, perkTrees, style);
                owner.SetPerkWindow(perkWindow);
            }
            // 준비 단계 Esc 메뉴(FLOW-04). Game.unity를 고치지 않고 실행 중에 붙인다.
            GamePauseMenu pauseMenu = go.AddComponent<GamePauseMenu>();
            pauseMenu.Configure(phaseView, style);
            owner.SetPauseMenu(pauseMenu);

            // 보스 체력바(SIEGE-09). Game.unity를 고치지 않고 실행 중에 붙인다.
            BossHealthHud bossHud = go.AddComponent<BossHealthHud>();
            bossHud.Configure(owner);
            owner.SetBossHud(bossHud);

            // 전투 상황판(UI-13 전투 HUD A안): 준비 사이드바 자리의 웨이브 머리 판과 아군·성문 칩. 실행 중에 붙인다.
            BattleStatusHud statusHud = go.AddComponent<BattleStatusHud>();
            statusHud.Configure(owner, style);
            owner.SetStatusHud(statusHud);

            // 플레이어 활(COMBAT-20). Game.unity를 고치지 않고 실행 중에 붙인다. 수치는 새 런 설정(RunStart)에 있다.
            PlayerBowSettings bowSettings = startConfig != null ? startConfig.PlayerBow : null;
            if (player != null && bowSettings != null)
            {
                PlayerBow bow = go.AddComponent<PlayerBow>();
                bow.Configure(flow, bowSettings, player, owner.ResolveSkillCamera);
                PlayerArrowHud arrowHud = go.AddComponent<PlayerArrowHud>();
                arrowHud.Configure(bow);
                owner.SetBow(bow, arrowHud);
            }
            // 플레이어 방패 방어(COMBAT-21). 활과 같이 실행 중에 붙이고 수치는 새 런 설정(RunStart)에 있다.
            PlayerGuardSettings guardSettings = startConfig != null ? startConfig.PlayerGuard : null;
            PlayerGuard guard = null;
            if (player != null && guardSettings != null)
            {
                guard = go.AddComponent<PlayerGuard>();
                guard.Configure(flow, guardSettings, player, Object.FindAnyObjectByType<SquadCommandInput>(FindObjectsInactive.Include));
                PlayerGuardHud guardHud = go.AddComponent<PlayerGuardHud>();
                guardHud.Configure(guard);
                owner.SetGuard(guard, guardHud);
            }
            // 플레이어 방향 근접 공격(COMBAT-23). 방패 다음에 붙여 방패를 들면 준비한 공격을 거둔다.
            PlayerMeleeSettings meleeSettings = startConfig != null ? startConfig.PlayerMelee : null;
            if (player != null && meleeSettings != null)
            {
                PlayerMelee melee = go.AddComponent<PlayerMelee>();
                melee.Configure(flow, meleeSettings, player, guard);
                PlayerMeleeHud meleeHud = go.AddComponent<PlayerMeleeHud>();
                meleeHud.Configure(melee);
                owner.SetMelee(melee, meleeHud);
            }
            // 액티브 스킬 입력·HUD(COMBAT-06). Game.unity를 고치지 않고 실행 중에 붙인다.
            if (player != null)
            {
                GameSkills skills = go.AddComponent<GameSkills>();
                skills.Configure(flow, settings, player, commander, owner.Morale, () => owner.RunLink, owner.ResolveSkillCamera);
                // 플레이어 스킬은 찍은 전투 트리 퍽으로 배운 것 중 장착한 것(COMBAT-06, Q-72).
                skills.PlayerSkills = () => owner.RunLink.State?.PlayerSkills();
                skills.HeroAuto = hero => hero.SkillAuto;
                SkillHud skillHud = go.AddComponent<SkillHud>();
                skillHud.Configure(skills);
                owner.SetSkills(skills, skillHud);
            }
            // 전투 효과(ART-10). 효과 묶음은 Resources에 있고, 없으면 효과 없이 진행한다.
            var vfxCues = Resources.Load<ProjectNeo.Vfx.BattleVfxCueSet>(ProjectNeo.Vfx.BattleVfxCueSet.ResourcePath);
            if (vfxCues != null)
            {
                BattleVfxPresenter vfx = go.AddComponent<BattleVfxPresenter>();
                vfx.Configure(vfxCues, player, owner.Guard, owner.Consumables, world);
                owner.SetVfx(vfx);
            }
            // 효과음(AUDIO-02). 소리 묶음은 Resources에 있고, 칸이 비어 있으면 그 소리는 내지 않는다.
            BattleSfxPresenter sfx = go.AddComponent<BattleSfxPresenter>();
            sfx.Configure(player, owner.Guard, owner.Consumables, owner.Bow, world, commander, owner.Morale);
            PrepSfxPresenter prepSfx = go.AddComponent<PrepSfxPresenter>();
            prepSfx.Configure(() => owner.RunLink.State, startFacilities,
                Object.FindAnyObjectByType<PreparationInteraction>(FindObjectsInactive.Include),
                Object.FindAnyObjectByType<PlacementController>(FindObjectsInactive.Include));
            owner.SetSfx(sfx, prepSfx);
        }
    }
}

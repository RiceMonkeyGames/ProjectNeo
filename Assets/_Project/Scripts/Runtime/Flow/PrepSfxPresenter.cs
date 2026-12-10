using System;
using System.Collections.Generic;
using ProjectNeo.Audio;
using ProjectNeo.Facilities;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 준비 단계 신호를 듣고 효과음을 낸다(AUDIO-02): 시설 창 열고 닫기, 골드 벌기·쓰기, 시설 업그레이드, 퍽 찍기,
    /// 준비 시계가 흐를 때, 기다리기, 건설 놓기. 전투 오브젝트에 실행 중에 붙는다(씬을 바꾸지 않는다).
    /// 런 데이터는 새 런·이어 하기에서 바뀌므로 매 프레임 같은 런인지 보고 다시 잇는다. 다시 이을 때는 소리를 내지 않는다.
    /// </summary>
    public sealed class PrepSfxPresenter : MonoBehaviour
    {
        Func<RunState> runSource;
        GameFacilities facilities;
        PreparationInteraction interaction;
        PlacementController placement;

        RunState run;
        int lastGold;
        bool facilityOpen;
        readonly List<FacilityState> hookedFacilities = new List<FacilityState>();
        bool configured;

        public void Configure(Func<RunState> runState, GameFacilities facilityWindow, PreparationInteraction prepInput,
            PlacementController placementController)
        {
            Unhook();
            runSource = runState;
            facilities = facilityWindow;
            interaction = prepInput;
            placement = placementController;
            configured = true;
            if (interaction != null) interaction.Waited += OnWaited;
            if (placement != null)
            {
                placement.PiecePlaced += OnPiecePlaced;
                placement.WeaponMounted += OnWeaponMounted;
            }
            facilityOpen = facilities != null && facilities.IsOpen;
            BindRun();
        }

        void OnDestroy() => Unhook();

        void Update()
        {
            if (!configured) return;
            BindRun();
            WatchFacilityWindow();
        }

        void WatchFacilityWindow()
        {
            bool open = facilities != null && facilities.IsOpen;
            if (open == facilityOpen) return;
            facilityOpen = open;
            Sfx.Play(open ? SfxCue.PopupOpen : SfxCue.PopupClose);
        }

        void BindRun()
        {
            RunState current = runSource != null ? runSource() : null;
            if (current == run)
            {
                // 시설 목록은 런 중에 늘 수 있다.
                if (run != null && run.Facilities.Count != hookedFacilities.Count) HookFacilities();
                return;
            }
            UnhookRun();
            run = current;
            if (run == null) return;
            lastGold = run.Wallet.Gold;
            run.Wallet.Changed += OnWalletChanged;
            run.PerkAllocated += OnPerkAllocated;
            run.Clock.Stepped += OnClockStepped;
            HookFacilities();
        }

        void HookFacilities()
        {
            foreach (FacilityState facility in hookedFacilities) if (facility != null) facility.Upgraded -= OnFacilityUpgraded;
            hookedFacilities.Clear();
            if (run == null) return;
            foreach (FacilityState facility in run.Facilities)
            {
                if (facility == null) continue;
                facility.Upgraded += OnFacilityUpgraded;
                hookedFacilities.Add(facility);
            }
        }

        void UnhookRun()
        {
            foreach (FacilityState facility in hookedFacilities) if (facility != null) facility.Upgraded -= OnFacilityUpgraded;
            hookedFacilities.Clear();
            if (run == null) return;
            run.Wallet.Changed -= OnWalletChanged;
            run.PerkAllocated -= OnPerkAllocated;
            run.Clock.Stepped -= OnClockStepped;
            run = null;
        }

        void Unhook()
        {
            UnhookRun();
            if (interaction != null) interaction.Waited -= OnWaited;
            if (placement != null)
            {
                placement.PiecePlaced -= OnPiecePlaced;
                placement.WeaponMounted -= OnWeaponMounted;
            }
            configured = false;
        }

        void OnWalletChanged()
        {
            if (run == null) return;
            int gold = run.Wallet.Gold;
            if (gold > lastGold) Sfx.Play(SfxCue.GoldEarn);
            else if (gold < lastGold) Sfx.Play(SfxCue.GoldSpend);
            lastGold = gold;
        }

        void OnPerkAllocated(PerkDefinition perk) => Sfx.Play(SfxCue.PerkActivate);

        void OnClockStepped(PrepClockStep step) => Sfx.Play(SfxCue.PrepClockTick);

        void OnFacilityUpgraded() => Sfx.Play(SfxCue.FacilityUpgrade);

        void OnWaited() => Sfx.Play(SfxCue.PrepWait);

        void OnPiecePlaced(PlacedStructure piece)
        {
            if (piece != null) Sfx.PlayAt(SfxCue.BuildPlace, piece.transform.position);
        }

        void OnWeaponMounted(PlacedSiegeWeapon weapon)
        {
            if (weapon != null) Sfx.PlayAt(SfxCue.BuildPlace, weapon.transform.position);
        }
    }
}

namespace ProjectNeo.Audio
{
    /// <summary>
    /// 게임이 내는 효과음 종류(AUDIO-02). <see cref="SfxCueSet"/>에서 종류마다 소리 정의 하나를 찾는다.
    /// 값은 에셋에 저장되므로 번호를 바꾸지 않는다. 묶음: 전투 0~, 공성 100~, 분대·사기 200~, 화면·준비 300~.
    /// </summary>
    public enum SfxCue
    {
        // 전투
        MeleeSwing = 0,
        HitFlesh = 1,
        Block = 2,
        SwingBounce = 3,
        UnitDeath = 4,
        PlayerHurt = 5,
        LowHealthWarning = 6,
        Stagger = 7,
        BowDraw = 8,
        BowRelease = 9,
        ArrowStick = 10,
        SkillCast = 11,
        SkillImpact = 12,
        PotionDrink = 13,
        /// <summary>물리 스킬(피해·경직) 시전 휘두르기(AUDIO-04).</summary>
        SkillStrikeCast = 14,
        /// <summary>경직 없는 물리 스킬 적중(회오리 베기 등).</summary>
        SkillStrikeImpact = 15,
        /// <summary>경직이 있는 물리 스킬 적중(방패 강타 등).</summary>
        SkillBashImpact = 16,

        // 공성·성
        CannonReady = 100,
        CannonFire = 101,
        ShellExplosion = 102,
        LadderRaise = 103,
        LadderSettle = 104,
        LadderTopple = 105,
        ClimberDislodged = 106,
        WallHit = 107,
        GateHit = 108,
        WallCollapse = 109,
        GateBreak = 110,
        GateOpen = 111,
        GateClose = 112,
        BuildPlace = 113,
        BuildDemolish = 114,
        GateRepair = 115,

        // 분대·사기(뿔피리·북·종, 말소리 없음 — Q-83)
        SquadSelect = 200,
        OrderMove = 201,
        OrderAttack = 202,
        OrderHold = 203,
        FormationCycle = 204,
        MoraleAwaken = 205,
        MoraleCollapse = 206,
        MoraleRout = 207,

        // 화면·준비
        UiHover = 300,
        UiClick = 301,
        PopupOpen = 302,
        PopupClose = 303,
        GoldEarn = 304,
        GoldSpend = 305,
        FacilityUpgrade = 306,
        PerkActivate = 307,
        PrepClockTick = 308,
        PrepWait = 309,
    }
}

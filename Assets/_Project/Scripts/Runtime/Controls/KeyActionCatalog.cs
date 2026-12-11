using System.Collections.Generic;

namespace ProjectNeo.Controls
{
    /// <summary>
    /// 바꿀 수 있는 키 동작 목록(UI-11). 기본 키는 설정 에셋과 같아야 하며 EditMode 검사가 지킨다.
    /// 시설·대포·사다리는 한 상호작용 키를 같이 쓴다. Esc, 시점 이동, 화면 클릭, 개발용 키는 넣지 않는다.
    /// </summary>
    public static class KeyActionCatalog
    {
        public const int SquadCount = 10;
        const KeyContext Walk = KeyContext.Exploration | KeyContext.Battle;
        const KeyContext Command = Walk | KeyContext.Cannon;
        const KeyContext TopDown = KeyContext.Construction | KeyContext.Placement;
        static readonly Dictionary<KeyActionId, KeyActionDefinition> byId = new Dictionary<KeyActionId, KeyActionDefinition>();
        static readonly List<KeyActionDefinition> all = Build();

        public static IReadOnlyList<KeyActionDefinition> All => all;
        public static KeyActionDefinition Get(KeyActionId id) => byId[id];
        public static bool Contains(KeyActionId id) => byId.ContainsKey(id);
        public static KeyActionId SelectSquad(int index) => (KeyActionId)((int)KeyActionId.SelectSquad1 + index);

        static List<KeyActionDefinition> Build()
        {
            var list = new List<KeyActionDefinition>();
            void Add(KeyActionId id, string name, KeyTab tab, KeyContext context, params string[] paths)
            {
                var definition = new KeyActionDefinition(id, name, tab, context, paths);
                list.Add(definition);
                byId.Add(id, definition);
            }
            Add(KeyActionId.MoveForward, "앞으로", KeyTab.Movement, Walk, "<Keyboard>/w", "<Keyboard>/upArrow");
            Add(KeyActionId.MoveBack, "뒤로", KeyTab.Movement, Walk, "<Keyboard>/s", "<Keyboard>/downArrow");
            Add(KeyActionId.MoveLeft, "왼쪽", KeyTab.Movement, Walk, "<Keyboard>/a", "<Keyboard>/leftArrow");
            Add(KeyActionId.MoveRight, "오른쪽", KeyTab.Movement, Walk, "<Keyboard>/d", "<Keyboard>/rightArrow");
            Add(KeyActionId.Jump, "점프", KeyTab.Movement, Walk, "<Keyboard>/space");
            Add(KeyActionId.Crouch, "웅크리기", KeyTab.Movement, Walk, "<Keyboard>/leftCtrl", "<Keyboard>/rightCtrl");
            Add(KeyActionId.Sprint, "달리기", KeyTab.Movement, Walk, "<Keyboard>/leftShift", "<Keyboard>/rightShift");
            Add(KeyActionId.ToggleView, "시점 전환", KeyTab.Movement, Walk, "<Keyboard>/y");

            Add(KeyActionId.Interact, "상호작용·대포·사다리", KeyTab.Preparation, Command | KeyContext.Construction, "<Keyboard>/f");
            Add(KeyActionId.Equipment, "장비", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/i");
            Add(KeyActionId.Organization, "부대 편성", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/o");
            Add(KeyActionId.SquadPlacement, "부대 배치", KeyTab.Preparation, KeyContext.Exploration | KeyContext.Placement, "<Keyboard>/p");
            Add(KeyActionId.EnemyPreview, "적 정보", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/v");
            Add(KeyActionId.Perks, "특성", KeyTab.Preparation, KeyContext.Exploration | KeyContext.Reward, "<Keyboard>/k");
            Add(KeyActionId.KeyList, "키 가이드", KeyTab.Preparation, Command, "<Keyboard>/h");
            Add(KeyActionId.MinimapZoomIn, "미니맵 확대", KeyTab.Preparation, Command, "<Keyboard>/equals");
            Add(KeyActionId.MinimapZoomOut, "미니맵 축소", KeyTab.Preparation, Command, "<Keyboard>/minus");
            Add(KeyActionId.StartBattle, "전투 시작 (길게)", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/b");
            Add(KeyActionId.Wait, "기다리기 (길게)", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/t");
            Add(KeyActionId.Scout, "정찰 (길게)", KeyTab.Preparation, KeyContext.Exploration, "<Keyboard>/r");

            Add(KeyActionId.BuildRotatePiece, "조각 회전", KeyTab.Construction, KeyContext.Construction, "<Keyboard>/r");
            Add(KeyActionId.BuildViewLeft, "시점 왼쪽 회전", KeyTab.Construction, TopDown, "<Keyboard>/q");
            Add(KeyActionId.BuildViewRight, "시점 오른쪽 회전", KeyTab.Construction, TopDown, "<Keyboard>/e");
            Add(KeyActionId.BuildViewReset, "시점 초기화", KeyTab.Construction, TopDown, "<Keyboard>/home");

            Add(KeyActionId.Attack, "공격", KeyTab.Battle, Walk, "<Mouse>/leftButton", "<Keyboard>/enter");
            Add(KeyActionId.SwapWeapon, "무기 교체", KeyTab.Battle, KeyContext.Battle, "<Keyboard>/r");
            Add(KeyActionId.FireCannon, "대포 발사", KeyTab.Battle, KeyContext.Cannon, "<Mouse>/leftButton");
            Add(KeyActionId.Skill1, "스킬 1", KeyTab.Battle, KeyContext.Battle, "<Keyboard>/z");
            Add(KeyActionId.Skill2, "스킬 2", KeyTab.Battle, KeyContext.Battle, "<Keyboard>/x");
            Add(KeyActionId.Skill3, "스킬 3", KeyTab.Battle, KeyContext.Battle, "<Keyboard>/c");
            Add(KeyActionId.CaptainCast, "영웅 스킬 (+ 스킬 키)", KeyTab.Battle, KeyContext.Battle, "<Keyboard>/alt");
            Add(KeyActionId.UseConsumable, "소모품 사용", KeyTab.Battle, KeyContext.Battle | KeyContext.Cannon, "<Keyboard>/q");

            for (int i = 0; i < SquadCount; i++)
                Add(SelectSquad(i), $"{i + 1}부대 선택", KeyTab.Squad, Command | KeyContext.Placement, "<Keyboard>/f" + (i + 1));
            Add(KeyActionId.SelectAll, "전체 선택", KeyTab.Squad, Command | KeyContext.Placement, "<Keyboard>/backquote");
            Add(KeyActionId.PreviousSquadPage, "이전 부대 페이지", KeyTab.Squad, Command | TopDown, "<Keyboard>/leftBracket");
            Add(KeyActionId.NextSquadPage, "다음 부대 페이지", KeyTab.Squad, Command | TopDown, "<Keyboard>/rightBracket");
            Add(KeyActionId.OrderMove, "부대 이동", KeyTab.Squad, Command, "<Keyboard>/1");
            Add(KeyActionId.OrderAttack, "부대 공격", KeyTab.Squad, Command, "<Keyboard>/2");
            Add(KeyActionId.OrderHold, "부대 정지", KeyTab.Squad, Command, "<Keyboard>/3");
            Add(KeyActionId.CycleFormation, "진형 바꾸기", KeyTab.Squad, Command, "<Keyboard>/g");
            Add(KeyActionId.DragFormation, "전열 끌기", KeyTab.Squad, Command, "<Mouse>/rightButton");
            return list;
        }
    }
}

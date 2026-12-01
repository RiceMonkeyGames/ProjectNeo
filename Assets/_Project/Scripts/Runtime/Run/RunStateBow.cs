using ProjectNeo.Economy;

namespace ProjectNeo.Run
{
    /// <summary>기본 활 지급(COMBAT-20).</summary>
    public sealed partial class RunState
    {
        bool startingBowGranted;

        /// <summary>
        /// 런에서 한 번만 기본 활을 준다. 활 칸이 비어 있으면 끼우고, 차 있으면 보관함에 넣는다.
        /// 이미 받았으면 다시 주지 않으므로 팔아도 다시 생기지 않는다. 예전 저장은 되살린 뒤 처음 한 번 받는다.
        /// </summary>
        public bool GrantStartingBow(ItemDefinition bow)
        {
            if (startingBowGranted || bow == null || bow.Slot != EquipmentSlot.Bow || Player == null) return false;
            startingBowGranted = true;
            ItemInstance item = Inventory.Add(bow);
            if (Player.Character.EquippedIn(EquipmentSlot.Bow) == null) Player.Character.TryEquip(item, Inventory);
            Changed?.Invoke();
            return true;
        }
    }
}

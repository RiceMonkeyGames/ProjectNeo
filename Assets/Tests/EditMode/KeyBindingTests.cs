using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ProjectNeo.Controls;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.Squads;
using UnityEditor;
using UnityEngine.InputSystem;

namespace ProjectNeo.Tests
{
    /// <summary>UI-11: 키 바꾸기 규칙(상황별 겹침, 서로 바꾸기, 되돌리기, 마우스 제한)과 저장.</summary>
    public class KeyBindingTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "ProjectNeoKeyBindingTests_" + System.Guid.NewGuid().ToString("N"));
            KeyBindings.UseStore(new KeyBindingStore(folder));
        }

        [TearDown]
        public void TearDown()
        {
            KeyBindings.UseStore(null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void Defaults_DoNotConflict_AndMouseDefaultsAreAllowed()
        {
            Assert.IsTrue(new KeyBindingSet().IsConsistent());
            foreach (KeyActionDefinition definition in KeyActionCatalog.All)
                if (KeyBindingSet.IsMouse(definition.DefaultPath)) Assert.IsTrue(definition.AllowsMouse, definition.Name);
        }

        [Test]
        public void Defaults_MatchTheGameSettingAssets()
        {
            const string root = "Assets/_Project/Data/GameFlow/";
            var squads = AssetDatabase.LoadAssetAtPath<SquadCommandSettings>(root + "Command.asset");
            var interaction = AssetDatabase.LoadAssetAtPath<PreparationInteractionSettings>(root + "Interaction.asset");
            var battle = AssetDatabase.LoadAssetAtPath<GameBattleSettings>(root + "Battle.asset");
            var cannon = AssetDatabase.LoadAssetAtPath<CannonOperatorSettings>(root + "CannonOperator.asset");
            var pairs = new Dictionary<KeyActionId, InputAction>
            {
                { KeyActionId.SelectAll, squads.SelectAll }, { KeyActionId.OrderMove, squads.Move },
                { KeyActionId.OrderAttack, squads.Attack }, { KeyActionId.OrderHold, squads.Hold },
                { KeyActionId.CycleFormation, squads.CycleFormation }, { KeyActionId.DragFormation, squads.DragFormation },
                { KeyActionId.PreviousSquadPage, squads.PreviousPage }, { KeyActionId.NextSquadPage, squads.NextPage },
                { KeyActionId.Interact, interaction.Interact }, { KeyActionId.Equipment, interaction.Equipment },
                { KeyActionId.Organization, interaction.Organization }, { KeyActionId.StartBattle, interaction.StartBattle },
                { KeyActionId.SquadPlacement, interaction.SquadPlacement }, { KeyActionId.Wait, interaction.Wait },
                { KeyActionId.Scout, interaction.Scout },
                { KeyActionId.EnemyPreview, interaction.EnemyPreview }, { KeyActionId.KeyList, interaction.KeyList },
                { KeyActionId.FireCannon, cannon.Fire }, { KeyActionId.UseConsumable, battle.UseConsumable },
                { KeyActionId.CaptainCast, battle.CaptainCastModifier },
                { KeyActionId.Skill1, battle.CastSkill[0] }, { KeyActionId.Skill2, battle.CastSkill[1] }, { KeyActionId.Skill3, battle.CastSkill[2] },
            };
            Assert.AreEqual(KeyActionCatalog.SquadCount, squads.SelectSquad.Length);
            for (int i = 0; i < squads.SelectSquad.Length; i++) pairs.Add(KeyActionCatalog.SelectSquad(i), squads.SelectSquad[i]);
            foreach (KeyValuePair<KeyActionId, InputAction> pair in pairs)
                Assert.AreEqual(pair.Value.bindings[0].path, KeyActionCatalog.Get(pair.Key).DefaultPath, pair.Key.ToString());
            // 대포와 사다리는 시설과 같은 상호작용 키를 쓴다.
            Assert.AreEqual(interaction.Interact.bindings[0].path, cannon.Interact.bindings[0].path);
            Assert.AreEqual(interaction.Interact.bindings[0].path, battle.Siege.PushLadder.bindings[0].path);
        }

        [Test]
        public void SameKey_IsFine_WhenTheActionsNeverRunTogether()
        {
            var set = new KeyBindingSet();
            Assert.AreEqual(KeyBindCheck.Ok, set.Check(KeyActionId.BuildRotatePiece, "<Keyboard>/z"), "a construction key may equal a battle skill");
            Assert.AreEqual(KeyBindCheck.NeedsSwap, set.Check(KeyActionId.Skill1, "<Keyboard>/x"));
        }

        [Test]
        public void Conflict_IsRefusedWithoutConsent_AndSwappedWithIt()
        {
            var set = new KeyBindingSet();
            Assert.IsFalse(set.Bind(KeyActionId.Skill1, "<Keyboard>/x", false));
            Assert.AreEqual("<Keyboard>/z", set.Path(KeyActionId.Skill1));
            Assert.IsTrue(set.Bind(KeyActionId.Skill1, "<Keyboard>/x", true));
            Assert.AreEqual("<Keyboard>/x", set.Path(KeyActionId.Skill1));
            Assert.AreEqual("<Keyboard>/z", set.Path(KeyActionId.Skill2));
            Assert.IsTrue(set.IsConsistent());
            Assert.IsTrue(set.Bind(KeyActionId.Skill1, "<Keyboard>/z", true));
            Assert.IsFalse(set.HasCustom, "swapping back leaves the defaults");
        }

        [Test]
        public void Swap_ThatWouldConflictAgain_IsBlocked()
        {
            var set = new KeyBindingSet();
            // 소모품(Q)을 F로 바꾸면 상호작용이 Q를 받아 건설 시점 회전(Q)과 또 겹친다.
            Assert.AreEqual(KeyBindCheck.SwapBlocked, set.Check(KeyActionId.UseConsumable, "<Keyboard>/f"));
            Assert.IsFalse(set.Bind(KeyActionId.UseConsumable, "<Keyboard>/f", true));
            Assert.IsFalse(set.HasCustom);
        }

        [Test]
        public void Escape_IsReserved_AndMouseIsForBattleActionsOnly()
        {
            var set = new KeyBindingSet();
            Assert.AreEqual(KeyBindCheck.Reserved, set.Check(KeyActionId.Jump, "<Keyboard>/escape"));
            Assert.AreEqual(KeyBindCheck.MouseNotAllowed, set.Check(KeyActionId.Equipment, "<Mouse>/backButton"));
            Assert.AreEqual(KeyBindCheck.MouseNotAllowed, set.Check(KeyActionId.SelectSquad1, "<Mouse>/backButton"));
            Assert.AreEqual(KeyBindCheck.Ok, set.Check(KeyActionId.Skill1, "<Mouse>/backButton"));
            // 전투 동작의 마우스 키를 마우스를 쓸 수 없는 동작이 받게 되는 교환은 막는다.
            Assert.AreEqual(KeyBindCheck.SwapBlocked, set.Check(KeyActionId.Attack, "<Keyboard>/i"));
        }

        [Test]
        public void SecondaryDefaultKey_IsTaken_WithoutChangingTheOtherActionsMainKey()
        {
            var set = new KeyBindingSet();
            Assert.IsTrue(set.Bind(KeyActionId.Jump, "<Keyboard>/rightShift", true));
            Assert.AreEqual("<Keyboard>/leftShift", set.Path(KeyActionId.Sprint));
            Assert.AreEqual(1, set.Paths(KeyActionId.Sprint).Count);
            Assert.IsTrue(set.Bind(KeyActionId.Jump, "<Keyboard>/space", true));
            Assert.IsFalse(set.HasCustom, "the secondary key comes back when it is free again");
        }

        [Test]
        public void EitherAltKey_ConflictsWithBothSides()
        {
            var set = new KeyBindingSet();
            Assert.AreEqual(KeyBindCheck.NeedsSwap, set.Check(KeyActionId.Skill1, "<Keyboard>/rightAlt"));
        }

        [Test]
        public void Store_KeepsBindings_AndABrokenFileFallsBackToDefaults()
        {
            Assert.IsTrue(KeyBindings.Bind(KeyActionId.Jump, "<Keyboard>/n", false));
            var store = new KeyBindingStore(folder);
            KeyBindings.UseStore(store);
            Assert.AreEqual("<Keyboard>/n", KeyBindings.Current.Path(KeyActionId.Jump));

            File.WriteAllText(store.FilePath, "{ not json");
            Assert.AreEqual(0, store.Load().entries.Count);
            Assert.IsNotEmpty(store.LastError);
        }

        [Test]
        public void Load_DropsUnknownEntries_AndResetsConflictingFiles()
        {
            var set = new KeyBindingSet();
            var data = new KeyBindingData();
            data.entries.Add(new KeyBindingEntry { action = 9999, path = "<Keyboard>/n" });
            data.entries.Add(new KeyBindingEntry { action = (int)KeyActionId.Equipment, path = "<Mouse>/leftButton" });
            Assert.IsTrue(set.Load(data));
            Assert.IsFalse(set.HasCustom);
            data.entries.Add(new KeyBindingEntry { action = (int)KeyActionId.Skill1, path = "<Keyboard>/x" });
            Assert.IsFalse(set.Load(data));
            Assert.IsFalse(set.HasCustom);
        }

        [Test]
        public void AttachedAction_FollowsChangesAndReset_AndKeepsTheGamepad()
        {
            var action = new InputAction("Sprint", InputActionType.Button);
            action.AddBinding("<Gamepad>/leftStickPress");
            action.AddBinding("<Keyboard>/leftShift");
            action.AddBinding("<Keyboard>/rightShift");
            KeyBindings.Attach(action, KeyActionId.Sprint);
            KeyBindings.Bind(KeyActionId.Sprint, "<Keyboard>/n", false);
            Assert.AreEqual("<Gamepad>/leftStickPress", action.bindings[0].effectivePath);
            Assert.AreEqual("<Keyboard>/n", action.bindings[1].effectivePath);
            Assert.AreEqual(string.Empty, action.bindings[2].effectivePath);
            KeyBindings.ResetAll();
            Assert.AreEqual("<Keyboard>/leftShift", action.bindings[1].effectivePath);
            Assert.AreEqual("<Keyboard>/rightShift", action.bindings[2].effectivePath);
            action.Dispose();
        }
    }
}

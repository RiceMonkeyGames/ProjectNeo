using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Walls;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectNeo.Tests
{
    /// <summary>SIEGE-28: 방어 시설 레벨 = 성벽 등급. 등급 표 읽기, 등급 전 저장의 등급 정하기, 등급 버튼 툴팁 문구.</summary>
    public class CastleTierRulesTests
    {
        readonly List<Object> created = new List<Object>();
        FacilityDefinition defense;
        BuildPieceDefinition wall, gate, bastion, tower;

        T Track<T>(T obj) where T : Object { created.Add(obj); return obj; }

        static FacilityLevel Tier(int gold, int wall, int tower, bool bastion, int health, BattlementStyle style) => new FacilityLevel
        {
            upgradeCost = new Cost(gold), battlementStyle = style,
            castleTier = CastleTier.Create(wall, tower, bastion, health),
        };

        [SetUp]
        public void SetUp()
        {
            // 사용자 결정 2026-11-30 표와 같은 값.
            defense = Track(FacilityDefinition.Create(FacilityType.Defense,
                Tier(0, 1, 0, false, 100, BattlementStyle.Parapet),
                Tier(60, 1, 2, true, 110, BattlementStyle.Parapet),
                Tier(100, 2, 2, true, 120, BattlementStyle.Crenellated),
                Tier(150, 2, 3, true, 130, BattlementStyle.Crenellated),
                Tier(200, 3, 3, true, 140, BattlementStyle.Crenellated),
                Tier(260, 3, 4, true, 150, BattlementStyle.Crenellated)));
            wall = Piece(BuildPieceKind.Wall, "Wall", Vector2Int.one);
            gate = Piece(BuildPieceKind.Gate, "Gate", Vector2Int.one);
            bastion = Piece(BuildPieceKind.Bastion, "Bastion", Vector2Int.one);
            tower = Piece(BuildPieceKind.Tower, "Tower", new Vector2Int(2, 2));
        }

        BuildPieceDefinition Piece(BuildPieceKind kind, string name, Vector2Int size)
        {
            BuildPieceDefinition piece = Track(BuildPieceDefinition.Create(kind, name, size, 5f, 100f));
            piece.name = name;
            return piece;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) Object.DestroyImmediate(obj);
            created.Clear();
        }

        [Test]
        public void LimitsFollowTheTierTable()
        {
            CastleTierLimits first = CastleTierRules.LimitsOf(defense, 0);
            Assert.IsTrue(first.Active);
            Assert.AreEqual(1, first.WallStoreyCap);
            Assert.IsFalse(first.TowersUnlocked);
            Assert.IsFalse(first.BastionsUnlocked);
            Assert.AreEqual(1f, first.HealthScale(BuildPieceKind.Wall));

            CastleTierLimits last = CastleTierRules.LimitsOf(defense, 5);
            Assert.AreEqual(3, last.WallStoreyCap);
            Assert.AreEqual(4, last.TowerStoreys);
            Assert.IsTrue(last.BastionsUnlocked);
            Assert.AreEqual(1.5f, last.HealthScale(BuildPieceKind.Wall), 1e-5f);
            Assert.AreEqual(1.5f, last.HealthScale(BuildPieceKind.Bastion), 1e-5f);
            Assert.AreEqual(1f, last.HealthScale(BuildPieceKind.Tower), "towers keep their own HP");
            Assert.AreEqual(1f, last.HealthScale(BuildPieceKind.Gate));
            Assert.AreEqual(4, CastleTierRules.LimitsOf(defense, 99).TowerStoreys, "levels past the table use the last tier");
        }

        [Test]
        public void DefenseWithoutTierValuesTurnsTheRuleOff()
        {
            FacilityDefinition old = Track(FacilityDefinition.Create(FacilityType.Defense,
                new FacilityLevel { battlementStyle = BattlementStyle.Parapet },
                new FacilityLevel { upgradeCost = new Cost(60), battlementStyle = BattlementStyle.Crenellated }));
            Assert.IsFalse(CastleTierRules.IsTiered(old));
            Assert.IsFalse(CastleTierRules.LimitsOf(old, 1).Active);
            Assert.AreEqual(string.Empty, CastleTierRules.Describe(old, 0, "60골드"));
        }

        [Test]
        public void RequiredLevelIsTheLowestTierThatAllowsWhatIsBuilt()
        {
            Assert.AreEqual(0, CastleTierRules.RequiredLevel(defense, 1, 0, false, BattlementStyle.Parapet));
            Assert.AreEqual(1, CastleTierRules.RequiredLevel(defense, 1, 0, true, BattlementStyle.Parapet), "bastions open at tier 2");
            Assert.AreEqual(1, CastleTierRules.RequiredLevel(defense, 1, 2, false, BattlementStyle.Parapet), "two-storey towers at tier 2");
            Assert.AreEqual(2, CastleTierRules.RequiredLevel(defense, 2, 0, false, BattlementStyle.Parapet), "two-storey walls at tier 3");
            Assert.AreEqual(2, CastleTierRules.RequiredLevel(defense, 1, 0, false, BattlementStyle.Crenellated), "old Defense Lv2 keeps its battlements");
            Assert.AreEqual(3, CastleTierRules.RequiredLevel(defense, 1, 3, false, BattlementStyle.Parapet));
            Assert.AreEqual(4, CastleTierRules.RequiredLevel(defense, 3, 2, true, BattlementStyle.Parapet));
            Assert.AreEqual(5, CastleTierRules.RequiredLevel(defense, 1, 4, false, BattlementStyle.Parapet));
            Assert.AreEqual(5, CastleTierRules.RequiredLevel(defense, 9, 9, true, BattlementStyle.Crenellated), "too much built: last tier");
        }

        [Test]
        public void TooltipShowsCurrentToNextTierAndCost()
        {
            string first = CastleTierRules.Describe(defense, 0, "60골드 · 장인 1명 1시간");
            StringAssert.Contains("성벽 1등급 → 2등급", first);
            StringAssert.Contains("성벽 최대 1층 (그대로)", first);
            StringAssert.Contains("지을 수 없음 → ", first);
            StringAssert.Contains("110%", first);
            StringAssert.Contains("해금: ", first);
            StringAssert.Contains("망루, 보루", first);
            StringAssert.Contains("60골드 · 장인 1명 1시간", first);

            string second = CastleTierRules.Describe(defense, 1, "100골드");
            StringAssert.Contains("성벽 2등급 → 3등급", second);
            StringAssert.Contains("성벽 2층", second);
            StringAssert.Contains("성가퀴", second);
            StringAssert.Contains("망루 2층 (그대로)", second);

            string top = CastleTierRules.Describe(defense, 5, "ignored");
            StringAssert.Contains("성벽 6등급 (최고 등급)", top);
            StringAssert.Contains("망루 4층", top);
            StringAssert.Contains("150%", top);
            StringAssert.DoesNotContain("ignored", top);
        }

        RunContentCatalog Content() => Track(RunContentCatalog.Create(facilities: new[] { defense },
            pieces: new[] { wall, gate, bastion, tower }));

        static CastlePieceRecord Record(string id, int x, int level, float health = 100f) =>
            new CastlePieceRecord { id = id, cellX = x, cellY = 0, level = level, health = health };

        static RunSnapshot OldSave(int defenseLevel, params CastlePieceRecord[] pieces)
        {
            var snapshot = new RunSnapshot();
            snapshot.facilities.Add(new FacilityRecord { type = (int)FacilityType.Defense, level = defenseLevel });
            snapshot.castle.pieces.AddRange(pieces);
            return snapshot;
        }

        int DefenseLevel(RunSnapshot snapshot) =>
            snapshot.facilities.Find(f => f.type == (int)FacilityType.Defense).level;

        [Test]
        public void OldSaveGetsTheLowestTierThatFitsItsCastleAndKeepsWallsFull()
        {
            // 2층 성벽 하나와 예전 방어 시설 2레벨(성가퀴): 3등급(레벨 2)이고, 가득 찬 성벽은 120%로 가득 찬 채 남는다.
            RunSnapshot snapshot = OldSave(1, Record("Wall", 3, 0), Record("Wall", 3, 1, 60f));
            var log = new List<string>();
            int changes = RunSaveMigration.Migrate(snapshot, Content(), null, null, log);

            Assert.AreEqual(2, DefenseLevel(snapshot));
            Assert.AreEqual(CastleTierRules.SaveVersion, snapshot.castleTierVersion);
            Assert.AreEqual(120f, snapshot.castle.pieces[0].health, 1e-3f);
            Assert.AreEqual(72f, snapshot.castle.pieces[1].health, 1e-3f, "damage is scaled with the new maximum");
            Assert.AreEqual(1, changes);
            StringAssert.Contains("castle tier set to 3", log[0]);
        }

        [Test]
        public void OldSaveTowersAndBastionsRaiseTheTierButTheGatehouseDoesNot()
        {
            // 런 시작 문루(성문 칸의 2층 성벽)는 처음부터 있으므로 등급을 올리지 않는다.
            RunSnapshot gatehouse = OldSave(0, Record("Gate", 5, 0), Record("Wall", 5, 1), Record("Wall", 6, 0));
            RunSaveMigration.Migrate(gatehouse, Content(), null, null);
            Assert.AreEqual(0, DefenseLevel(gatehouse));
            Assert.AreEqual(100f, gatehouse.castle.pieces[1].health, "tier 1 keeps 100% HP");

            RunSnapshot towers = OldSave(0, Record("Tower", 2, 0), Record("Tower", 2, 1), Record("Tower", 2, 2), Record("Bastion", 8, 0));
            RunSaveMigration.Migrate(towers, Content(), null, null);
            Assert.AreEqual(3, DefenseLevel(towers), "a three-storey tower needs tier 4");
            Assert.AreEqual(100f, towers.castle.pieces[0].health, "tower HP is not scaled");
            Assert.AreEqual(130f, towers.castle.pieces[3].health, 1e-3f, "bastion HP follows the tier");
        }

        [Test]
        public void SavesWithTiersAreLeftAlone()
        {
            RunSnapshot snapshot = OldSave(0, Record("Wall", 3, 0), Record("Wall", 3, 1));
            snapshot.castleTierVersion = CastleTierRules.SaveVersion;
            Assert.AreEqual(0, RunSaveMigration.Migrate(snapshot, Content(), null, null));
            Assert.AreEqual(0, DefenseLevel(snapshot));
            Assert.AreEqual(100f, snapshot.castle.pieces[1].health);
        }
    }
}

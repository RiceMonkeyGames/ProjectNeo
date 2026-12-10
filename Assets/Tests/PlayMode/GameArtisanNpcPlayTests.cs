using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.Town;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    [Category(PlayModeCategories.GameScene)]
    public sealed class GameArtisanNpcPlayTests
    {
        static int cleanup;
        ArtisanDirector director;
        GameBuildEconomy build;
        ConstructionWorld world;
        string saveDirectory;
        float capture;
        RunState State => build.Work.Run;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            saveDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ArtisanNpc_" + System.Guid.NewGuid().ToString("N"));
            GameSession.UseSaveStore(new MetaSaveStore(saveDirectory));
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return Ready();
            State.Wallet.AddGold(1000);
        }

        IEnumerator Ready()
        {
            yield return null; yield return null;
            director = Object.FindAnyObjectByType<ArtisanDirector>();
            build = Object.FindAnyObjectByType<GameBuildEconomy>();
            world = Object.FindAnyObjectByType<ConstructionWorld>();
            for (int frame = 0; frame < 600 && (world.IsRebuilding || world.RebuildPending); frame++) yield return null;
            Assert.IsNotNull(director);
            for (int frame = 0; frame < 60 && (director.Artisans.Count == 0 || !director.Artisans.All(a => a.Agent.enabled && a.Agent.isOnNavMesh)); frame++)
                yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("ArtisanNpcCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); GameSession.UseSaveStore(null);
            Time.captureDeltaTime = capture;
            if (System.IO.Directory.Exists(saveDirectory)) System.IO.Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator HireAndContinue_RestoreExactRoster_WithoutCombatBodiesOrColliders()
        {
            Assert.AreEqual(State.ArtisanCount, director.Artisans.Count);
            Assert.IsTrue(director.Artisans.All(a => a.Agent.enabled && a.Agent.isOnNavMesh));
            int actors = Object.FindObjectsByType<CharacterActor>().Length;
            Assert.IsTrue(build.Work.HireArtisan());
            Assert.AreEqual(State.ArtisanCount, director.Artisans.Count, "hire spawns synchronously from RunState.Changed");
            Assert.AreEqual(actors, Object.FindObjectsByType<CharacterActor>().Length);
            Assert.IsTrue(director.Artisans.All(a => a.GetComponentsInChildren<Collider>(true).Length == 0));
            Assert.IsTrue(director.Artisans.All(a => a.GetComponentInChildren<Animator>().isHuman));
            int count = State.ArtisanCount;
            RunSnapshot snapshot = Object.FindAnyObjectByType<GameBattleController>().RunLink.CaptureSnapshot();
            GameSession.SelectSlot(0);
            Assert.IsTrue(GameSession.SaveRun(snapshot));
            GameSession.Reset();
            Assert.IsTrue(GameSession.ContinueRun(0));
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return Ready();
            Assert.AreEqual(count, State.ArtisanCount);
            Assert.AreEqual(count, director.Artisans.Count);
        }

        [UnityTest]
        public IEnumerator ActiveRepair_WalksAndHammers_CancelAndCompletionReleaseAssignments()
        {
            PlacedStructure[] pieces = world.Structures.Where(p => p.Placement.Definition.Kind == BuildPieceKind.Wall)
                .OrderBy(p => (p.transform.position - director.GatheringPoint).sqrMagnitude).Take(3).ToArray();
            foreach (PlacedStructure piece in pieces)
            {
                piece.ReceiveDamage(piece.Health.Maximum * 0.5f);
                Assert.IsTrue(build.Work.OrderRepair(piece, 10));
            }
            WorkOrder waiting = build.Work.OrderOf(pieces[2]);
            for (int frame = 0; frame < 60 && director.Assignments.Count(a => a != null) < State.ArtisanCount; frame++) yield return null;
            Assert.AreEqual(State.ArtisanCount, director.Assignments.Count(a => a != null));
            Assert.IsFalse(director.Assignments.Contains(waiting));
            Assert.IsTrue(build.Work.Move(waiting, true));
            Assert.IsTrue(build.Work.Move(waiting, true));
            for (int frame = 0; frame < 60 && !director.Assignments.Contains(waiting); frame++) yield return null;
            Assert.IsTrue(director.Assignments.Contains(waiting));
            Time.captureDeltaTime = 0.1f;
            try
            {
                for (int frame = 0; frame < 2000 && !director.Artisans.Any(a => a.State == TownResidentState.Working); frame++) yield return null;
            }
            finally { Time.captureDeltaTime = 1f / 30f; }
            Assert.IsTrue(director.Artisans.Any(a => a.State == TownResidentState.Working), "reachable ground worksite is reached");
            TownResident working = director.Artisans.First(a => a.State == TownResidentState.Working);
            yield return null;
            Assert.IsTrue(working.GetComponentInChildren<Animator>().GetBool(ArtisanWorkVisual.WorkingParameter));
            Assert.IsTrue(build.Work.CancelOrder(waiting));
            for (int frame = 0; frame < 60 && director.Assignments.Contains(waiting); frame++) yield return null;
            Assert.IsFalse(director.Assignments.Contains(waiting));
            Assert.Greater(build.Work.FinishAllForTesting(), 0);
            for (int frame = 0; frame < 60 && (director.Assignments.Any(a => a != null) || director.Artisans.Any(a => a.State == TownResidentState.Working)); frame++) yield return null;
            Assert.IsTrue(director.Assignments.All(a => a == null));
            Assert.IsFalse(director.Artisans.Any(a => a.State == TownResidentState.Working));
        }

        [UnityTest]
        public IEnumerator Battle_SheltersAndReturns_WithNoCharacterActorMembership()
        {
            var battle = Object.FindAnyObjectByType<GameBattleController>();
            Assert.IsTrue(battle.TryStartBattle());
            Assert.IsTrue(director.Artisans.All(a => a.State == TownResidentState.Fleeing || a.State == TownResidentState.Hidden));
            Assert.IsTrue(director.Artisans.All(a => a.GetComponent<CharacterActor>() == null));
            Time.captureDeltaTime = 0.1f;
            try
            {
                for (int frame = 0; frame < 450 && director.Artisans.Any(a => a.gameObject.activeSelf); frame++) yield return null;
            }
            finally { Time.captureDeltaTime = 1f / 30f; }
            Assert.IsTrue(director.Artisans.All(a => a.State == TownResidentState.Hidden && !a.gameObject.activeSelf));
            GameSession.Flow.FinishBattle(BattleOutcome.Victory);
            yield return null;
            GameSession.Flow.ContinueToNextStage();
            yield return null;
            Assert.AreEqual(State.ArtisanCount, director.Artisans.Count);
            Assert.IsTrue(director.Artisans.All(a => a.gameObject.activeSelf && a.Agent.isOnNavMesh));
        }
    }
}

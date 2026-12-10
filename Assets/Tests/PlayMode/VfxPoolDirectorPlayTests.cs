using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Flow;
using ProjectNeo.Vfx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// ART-10: 효과 관리자가 미리 만든 오브젝트를 돌려 쓰는지, 상한·대기·거리 규칙을 지키는지,
    /// 전투 종료와 씬 전환 뒤에 켜진 효과나 새는 오브젝트가 남지 않는지 본다.
    /// 효과 프리팹 대신 테스트에서 만든 작은 파티클 오브젝트를 쓴다.
    /// </summary>
    public class VfxPoolDirectorPlayTests
    {
        static int cleanup;
        bool loadedScenes;
        float capture;
        GameObject template;
        readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            template = new GameObject("VfxTestTemplate");
            template.SetActive(false);
            template.AddComponent<ParticleSystem>();
            template.AddComponent<BoxCollider>();
            template.AddComponent<Light>();
            // 씬을 바꾸는 테스트에서도 효과 원본이 사라지지 않게 한다. 끝나면 TearDown이 지운다.
            Object.DontDestroyOnLoad(template);
            created.Add(template);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (VfxPoolDirector.HasInstance) Object.Destroy(VfxPoolDirector.Instance.gameObject);
            foreach (Object item in created) if (item != null) Object.Destroy(item);
            created.Clear();
            yield return null;

            // 씬을 직접 연 테스트만 씬을 정리한다. 처음 테스트 씬을 내리면 테스트 실행기가 멈춘다.
            if (loadedScenes)
            {
                loadedScenes = false;
                while (SceneSwitcher.IsLoading) yield return null;
                Scene empty = SceneManager.CreateScene("VfxPoolDirectorCleanup" + cleanup++);
                SceneManager.SetActiveScene(empty);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                    if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            }
            Time.captureDeltaTime = capture;
        }

        VfxPoolDirector CreateDirector(int maxActive = 96)
        {
            var budget = VfxBudgetSettings.Create(maxActive);
            created.Add(budget);
            return VfxPoolDirector.Create(budget);
        }

        VfxCueDefinition Cue(int cap, float cooldown = 0f, float cull = 0f, float lifetime = 2f, bool allowLights = false)
        {
            VfxCueDefinition cue = VfxCueDefinition.Create(template, cap, cooldown, cull, lifetime, allowLights);
            cue.name = $"TestCue{created.Count}";
            created.Add(cue);
            return cue;
        }

        static int CountActiveChildren(Transform root)
        {
            int count = 0;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.GetComponent<ParticleSystem>() != null && child.gameObject.activeInHierarchy) count++;
            return count;
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator Prewarm_CreatesCapInstancesInactiveAndPresentationOnly()
        {
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 5);
            director.Prewarm(cue);
            yield return null;

            Assert.AreEqual(5, director.PooledCountOf(cue));
            Assert.AreEqual(0, director.ActiveCount);
            Assert.AreEqual(0, CountActiveChildren(director.transform), "미리 만든 효과는 꺼진 채로 기다린다.");
            foreach (ParticleSystem system in director.GetComponentsInChildren<ParticleSystem>(true))
            {
                Assert.IsFalse(system.main.playOnAwake);
                Assert.AreEqual(ParticleSystemStopAction.None, system.main.stopAction);
                Assert.IsFalse(system.GetComponent<Collider>().enabled, "효과는 게임 규칙에 닿지 않는다.");
                Assert.IsFalse(system.GetComponent<Light>().enabled, "허용하지 않은 효과의 조명은 꺼진다.");
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode);
            }
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator AllowLights_KeepsLightOnlyForThatCue()
        {
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition lit = Cue(cap: 1, allowLights: true);
            director.Prewarm(lit);
            yield return null;
            Light light = director.GetComponentInChildren<Light>(true);
            Assert.IsNotNull(light);
            Assert.IsTrue(light.enabled, "대포 불꽃처럼 허용한 효과만 조명을 남긴다.");
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator SpawnPastCueCap_RecyclesOldestWithoutNewObjects()
        {
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 3);
            director.Prewarm(cue);
            int objectsBefore = director.GetComponentsInChildren<Transform>(true).Length;

            for (int i = 0; i < 10; i++)
                Assert.IsTrue(director.Spawn(cue, new Vector3(i, 0f, 0f), Quaternion.identity), "새 효과는 버리지 않고 오래된 것을 돌려 쓴다.");
            yield return null;

            Assert.AreEqual(3, director.ActiveCountOf(cue));
            Assert.AreEqual(3, director.PooledCountOf(cue));
            Assert.AreEqual(3, CountActiveChildren(director.transform));
            Assert.AreEqual(objectsBefore, director.GetComponentsInChildren<Transform>(true).Length, "돌려 쓰는 동안 오브젝트를 새로 만들지 않는다.");
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator SpawnPastGlobalCap_StaysWithinBudget()
        {
            VfxPoolDirector director = CreateDirector(maxActive: 4);
            VfxCueDefinition first = Cue(cap: 3);
            VfxCueDefinition second = Cue(cap: 3);
            for (int i = 0; i < 3; i++) director.Spawn(first, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 3; i++) director.Spawn(second, Vector3.zero, Quaternion.identity);
            yield return null;

            Assert.AreEqual(4, director.ActiveCount);
            Assert.AreEqual(4, CountActiveChildren(director.transform), "전체 상한을 넘으면 가장 오래된 효과를 거둔다.");
            Assert.AreEqual(3, director.ActiveCountOf(second));
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator ExpiredEffects_ReturnToPool()
        {
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 2, lifetime: 0.1f);
            Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity));
            Assert.IsTrue(director.Spawn(cue, Vector3.one, Quaternion.identity));
            Assert.AreEqual(2, director.ActiveCount);

            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(0, director.ActiveCount);
            Assert.AreEqual(0, CountActiveChildren(director.transform));
            Assert.AreEqual(2, director.PooledCountOf(cue), "끝난 효과는 지우지 않고 다시 쓴다.");
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator SameSourceWithinCooldown_IsSkipped()
        {
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 4, cooldown: 0.15f);
            var unitA = new GameObject("UnitA");
            var unitB = new GameObject("UnitB");
            created.Add(unitA);
            created.Add(unitB);

            Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity, unitA));
            Assert.IsFalse(director.Spawn(cue, Vector3.zero, Quaternion.identity, unitA), "같은 유닛은 0.15초 안에 다시 내지 않는다.");
            Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity, unitB), "다른 유닛은 따로 센다.");

            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity, unitA), "대기가 끝나면 다시 낸다.");
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator FarFromCamera_IsCulled()
        {
            var cameraObject = new GameObject("VfxTestCamera", typeof(Camera)) { tag = "MainCamera" };
            created.Add(cameraObject);
            yield return null;
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition hit = Cue(cap: 4, cull: 60f);
            VfxCueDefinition blast = Cue(cap: 4, cull: 200f);

            Assert.IsFalse(director.Spawn(hit, new Vector3(0f, 0f, 61f), Quaternion.identity), "60m 밖의 타격은 내지 않는다.");
            Assert.IsTrue(director.Spawn(hit, new Vector3(0f, 0f, 59f), Quaternion.identity));
            Assert.IsTrue(director.Spawn(blast, new Vector3(0f, 0f, 150f), Quaternion.identity), "폭발은 200m까지 보인다.");
            Assert.IsFalse(director.Spawn(blast, new Vector3(0f, 0f, 201f), Quaternion.identity));
        }

        [UnityTest, Category(PlayModeCategories.Fast)]
        public IEnumerator ReturnAllIfPresent_StopsEverythingAndDoesNotCreateDirector()
        {
            VfxPoolDirector.ReturnAllIfPresent();
            Assert.IsFalse(VfxPoolDirector.HasInstance, "전투 종료 처리는 Director를 새로 만들지 않는다.");

            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 4);
            for (int i = 0; i < 4; i++) director.Spawn(cue, Vector3.zero, Quaternion.identity);
            Assert.AreEqual(4, director.ActiveCount);

            VfxPoolDirector.ReturnAllIfPresent();
            yield return null;

            Assert.AreEqual(0, director.ActiveCount);
            Assert.AreEqual(0, CountActiveChildren(director.transform));
            Assert.AreEqual(4, director.PooledCountOf(cue));
        }

        [UnityTest, Category(PlayModeCategories.GameScene)]
        public IEnumerator SceneTransitions_KeepOneDirectorAndNoLeakedEffects()
        {
            loadedScenes = true;
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            yield return null;
            VfxPoolDirector director = CreateDirector();
            VfxCueDefinition cue = Cue(cap: 6, cooldown: 1f);
            var unit = new GameObject("UnitA");
            Object.DontDestroyOnLoad(unit);
            created.Add(unit);
            for (int i = 0; i < 6; i++) director.Spawn(cue, new Vector3(i, 0f, 0f), Quaternion.identity);
            Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity, unit));
            Assert.IsFalse(director.Spawn(cue, Vector3.zero, Quaternion.identity, unit));
            // Game 씬은 전투 효과를 미리 만들어 같은 Director에 더한다. 처음 들어갔을 때 수를 재고, 다시 들어가도 늘지 않는지 본다.
            int objects = -1;

            foreach (string sceneName in new[] { "Game", "Title", "Game" })
            {
                yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                yield return null;

                Assert.IsTrue(director != null, $"{sceneName}: 씬이 바뀌어도 Director는 남는다.");
                Assert.AreSame(director, VfxPoolDirector.Instance);
                Assert.AreEqual(1, Object.FindObjectsByType<VfxPoolDirector>().Length);
                Assert.AreEqual(0, director.ActiveCount, $"{sceneName}: 씬이 바뀌면 켜진 효과를 모두 거둔다.");
                Assert.AreEqual(0, CountActiveChildren(director.transform));
                int now = director.GetComponentsInChildren<Transform>(true).Length;
                if (objects < 0) objects = now;
                else Assert.AreEqual(objects, now, $"{sceneName}: 씬을 오가도 효과 오브젝트가 늘거나 줄지 않는다.");
                Assert.AreEqual(6, director.PooledCountOf(cue));
                Assert.IsTrue(director.Spawn(cue, Vector3.zero, Quaternion.identity, unit), $"{sceneName}: 씬이 바뀌면 대기 기록도 지운다.");
                director.ReturnAll();
            }
        }
    }
}

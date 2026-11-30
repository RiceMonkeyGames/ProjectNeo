using System.IO;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Controls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>3인칭 시점 규칙과 시점 저장(COMBAT-26).</summary>
    public class ThirdPersonViewTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "ProjectNeoView_" + Path.GetRandomFileName());
            PlayerViewPreference.UseStore(new PlayerViewStore(folder));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerViewPreference.UseStore(null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void Distance_PullsInAtOnce_AndReturnsSlowly()
        {
            Assert.AreEqual(1f, ThirdPersonViewRules.NextDistance(4f, 1f, 8f, 0.1f), 0.001f);
            Assert.AreEqual(1.8f, ThirdPersonViewRules.NextDistance(1f, 4f, 8f, 0.1f), 0.001f);
            Assert.AreEqual(4f, ThirdPersonViewRules.NextDistance(3.9f, 4f, 8f, 0.1f), 0.001f);
        }

        [Test]
        public void AimRay_StartsBesideThePlayer_OnTheSameLine()
        {
            var center = new Ray(new Vector3(0.5f, 2f, -4f), Vector3.forward);
            Ray ray = ThirdPersonViewRules.AimRay(center, new Vector3(0f, 1.6f, 0f));
            Assert.Less((ray.origin - new Vector3(0.5f, 2f, 0f)).magnitude, 0.001f);
            Assert.Less((ray.direction - center.direction).magnitude, 0.001f);
            Assert.Less((ThirdPersonViewRules.AimRay(center, new Vector3(0f, 1.6f, -9f)).origin - center.origin).magnitude, 0.001f);
        }

        [Test]
        public void Preference_StartsInThirdPerson_AndIsRemembered()
        {
            Assert.AreEqual(PlayerViewMode.ThirdPerson, PlayerViewPreference.Mode);
            PlayerViewPreference.Set(PlayerViewMode.FirstPerson);
            PlayerViewPreference.UseStore(new PlayerViewStore(folder));
            Assert.AreEqual(PlayerViewMode.FirstPerson, PlayerViewPreference.Mode);
        }

        [TestCase("not json")]
        [TestCase("{\"version\":1,\"mode\":7}")]
        public void Store_BrokenFile_FallsBackToThirdPerson(string text)
        {
            Directory.CreateDirectory(folder);
            var store = new PlayerViewStore(folder);
            File.WriteAllText(store.FilePath, text);
            Assert.AreEqual(PlayerViewMode.ThirdPerson, store.Load());
            Assert.IsNotEmpty(store.LastError);
        }

        [Test]
        public void OldKeySave_UsingTheNewDefaultKey_KeepsItsKeys()
        {
            string key = KeyActionCatalog.Get(KeyActionId.ToggleView).DefaultPath;
            var data = new KeyBindingData();
            data.entries.Add(new KeyBindingEntry { action = (int)KeyActionId.Jump, path = key });
            var set = new KeyBindingSet();
            Assert.IsTrue(set.Load(data));
            Assert.AreEqual(key, set.Path(KeyActionId.Jump));
            Assert.AreNotEqual(key, set.Path(KeyActionId.ToggleView));
            Assert.IsTrue(set.IsConsistent());
        }
    }
}

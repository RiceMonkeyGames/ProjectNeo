using System.IO;
using NUnit.Framework;
using ProjectNeo.Characters;

namespace ProjectNeo.Tests
{
    /// <summary>PlayMode 테스트가 이 PC에서 고른 시점(COMBAT-26)을 읽거나 고치지 않게 임시 폴더를 쓴다.</summary>
    [SetUpFixture]
    public class PlayerViewPlayModeSetUp
    {
        static string folder;

        [OneTimeSetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "ProjectNeoPlayModeView_" + System.Guid.NewGuid().ToString("N"));
            UseShared();
        }

        /// <summary>따로 바꾼 저장 위치를 공용 임시 폴더로 되돌린다.</summary>
        public static void UseShared() => PlayerViewPreference.UseStore(folder != null ? new PlayerViewStore(folder) : null);

        [OneTimeTearDown]
        public void TearDown()
        {
            PlayerViewPreference.UseStore(null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            folder = null;
        }
    }
}

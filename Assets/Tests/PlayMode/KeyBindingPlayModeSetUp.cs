using System.IO;
using NUnit.Framework;
using ProjectNeo.Controls;

namespace ProjectNeo.Tests
{
    /// <summary>PlayMode 테스트가 이 PC에서 바꾼 키(UI-11)를 읽거나 고치지 않게 임시 폴더를 쓴다.</summary>
    [SetUpFixture]
    public class KeyBindingPlayModeSetUp
    {
        string folder;

        [OneTimeSetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "ProjectNeoPlayModeKeys_" + System.Guid.NewGuid().ToString("N"));
            KeyBindings.UseStore(new KeyBindingStore(folder));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            KeyBindings.UseStore(null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}

using MCPForUnity.Editor.Dependencies;
using NUnit.Framework;

namespace MCPForUnityTests.Editor
{
    /// <summary>
    /// Checks the one-click installer requirements without installing user tools.
    /// </summary>
    public class UvInstallerTests
    {
        [Test]
        public void InstallRequiresVerifiedBinaryWheel()
        {
            StringAssert.Contains("--require-hashes", UvInstaller.PipArguments);
            StringAssert.Contains("--only-binary=:all:", UvInstaller.PipArguments);
            StringAssert.Contains("--no-deps", UvInstaller.PipArguments);
        }

        [Test]
        public void IsSupported_IsTrueOnDesktopEditorPlatforms()
        {
            // EditMode tests only run on Windows/macOS/Linux editors, all of which are supported.
            Assert.IsTrue(UvInstaller.IsSupported);
        }
    }
}

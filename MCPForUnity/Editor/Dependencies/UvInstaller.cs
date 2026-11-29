using System;
using System.Runtime.InteropServices;
using System.IO;
using MCPForUnity.Editor.Helpers;

namespace MCPForUnity.Editor.Dependencies
{
    /// <summary>
    /// Bootstraps uv from a hash-verified platform wheel. The caller owns confirmation and dependency detection.
    /// </summary>
    public static class UvInstaller
    {
        public readonly struct UvInstallResult
        {
            public readonly bool Success;
            public readonly string Output;

            public UvInstallResult(bool success, string output)
            {
                Success = success;
                Output = output ?? string.Empty;
            }
        }

        /// <summary>One-click install is available on Windows, macOS and Linux.</summary>
        public static bool IsSupported =>
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ||
            RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

        public const string Version = "0.13.10";
        // SHA-256 digests published for this release's platform wheels on PyPI.
        private static readonly string[] WheelHashes = {
            "c85a2ecb62d09d61904f5405b525fcc51f971d081f8508a881fa2f9bae7543a7",
            "19a76fd50a6a2bba38ee088d8336566856569be08196865f98132a08806581fc",
            "2a9ff188b442419c7aadebc445fcc1f287b25f99af50fa6d563b90cc0047b7cf",
            "e89dd26ea831dde70639ba0a798fa04a4c7c0226fd2b241da86218bfa370e495",
            "5bcf77c50760146ff7b41022ab7aeb1954d42dd47b89fad36b43a1a8a43da994",
            "bf7174b00c88879d4a1019b51256bbdb2dd61c55c7dc896031e16d090e380ce6",
            "7fa025c4b0f33b9a5357252e1be058d94157e13bfb8ae45d7e27cfce3759c65d",
            "50bee2a59ea9422b493aabc0cde9288f58fbcf6e8d688c30c4ecd8309459cac1",
            "e52a1af7f97b717572f9e2bd69e54eb253b2c88a705500e35811c21106c439d4",
            "7cc9c41b43d583e34c781fd3446405b06e9c5fa2db468ce2a534d353db6429e5",
            "ee3bca6523ed93c3ae0d1a90c2733be307f5f7cc5287c746214e93a3bae0da13",
            "a52ee170c00d4de1d42026c4dbb00c5d7f327edcf2b2bddeecd0cfb169868ac7",
            "a9636b4430a9b8a37ecc4d85111d1fd2560ef616edf5301b84f474073bf89e2f",
            "771a749b34477501092c9fe6d5e52f45cef944d875b0f2e2c989047a2ee647ab",
            "ee403b6bbcfda1bc7db269be5c40c1624df27b3b838d3f8a416648e00e2de5d4",
            "3bf1c1b13cac2533a342ca16b1c5f41347cd399404c9477a04ff79c5f7cb4dea",
            "d87b9cf8165f2b3cc596e856b5bf794da9cfad6d1b110ca9d87eed42a15b3684",
            "8b0a15613aae9a3e1c134bb5ee706583af0addced7eb1add992f8b1b3e3a92a0",
        };

        internal const string PipArguments = "-I -m pip --isolated --disable-pip-version-check install " +
            "--index-url https://pypi.org/simple --require-hashes --no-deps --only-binary=:all: --no-compile " +
            "--target staged -r requirements.txt";

        public static UvInstallResult Run(string pythonPath, int timeoutMs = 180000)
        {
            string bin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin");
            string stage = Path.Combine(bin, ".uv-install-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(stage);
                File.WriteAllText(Path.Combine(stage, "requirements.txt"),
                    "uv==" + Version + " --hash=sha256:" + string.Join(" --hash=sha256:", WheelHashes));
                if (!ExecPath.TryRun(pythonPath, PipArguments, stage, out string stdout, out string stderr, timeoutMs))
                    return new UvInstallResult(false, Combine(stdout, stderr));

                bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
                string staged = Path.Combine(stage, "staged");
                string uvName = windows ? "uv.exe" : "uv";
                string uvxName = windows ? "uvx.exe" : "uvx";
                string source = Path.Combine(staged, windows ? "Scripts" : "bin");
                if (!File.Exists(Path.Combine(source, uvName)) || !File.Exists(Path.Combine(source, uvxName)))
                    throw new IOException("The verified wheel did not install both uv and uvx.");

                // Only publish into an existing path if a previous run already installed identical bytes.
                foreach (var name in new[] { uvName, uvxName })
                {
                    var destination = Path.Combine(bin, name);
                    if (File.Exists(destination) && !SameContents(Path.Combine(source, name), destination))
                        throw new IOException($"A different executable already exists at {destination}. Use its package manager to repair it.");
                }
                foreach (var name in new[] { uvxName, uvName })
                {
                    string destination = Path.Combine(bin, name);
                    if (!File.Exists(destination))
                        File.Move(Path.Combine(source, name), destination);
                }
                return new UvInstallResult(true, $"Installed verified uv tools to {bin}");
            }
            catch (Exception ex)
            {
                return new UvInstallResult(false, ex.Message);
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static bool SameContents(string staged, string installed)
        {
            using var hash = System.Security.Cryptography.SHA256.Create();
            using var first = File.OpenRead(staged);
            using var second = File.OpenRead(installed);
            return first.Length == second.Length &&
                Convert.ToBase64String(hash.ComputeHash(first)) == Convert.ToBase64String(hash.ComputeHash(second));
        }

        private static string Combine(string stdout, string stderr)
        {
            string outText = (stdout ?? string.Empty).Trim();
            string errText = (stderr ?? string.Empty).Trim();
            string combined =
                string.IsNullOrEmpty(errText) ? outText :
                string.IsNullOrEmpty(outText) ? errText :
                outText + "\n" + errText;

            // Keep dialogs readable — echo only the tail of long installer output.
            const int max = 1500;
            if (combined.Length > max)
            {
                combined = "…" + combined.Substring(combined.Length - max);
            }
            return combined;
        }
    }
}

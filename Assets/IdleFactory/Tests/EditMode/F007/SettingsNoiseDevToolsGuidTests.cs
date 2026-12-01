using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T626 (C-spike safeguard S7): <c>scripts/check-settings-noise.ps1</c> flags the GUID of a DevTools or prototype asset in <c>QualitySettings.asset</c> or <c>GraphicsSettings.asset</c>, so the
    /// commit that would assign the dev-only URP asset to a quality level (and so pack it into a release build) is stopped before it lands. The test builds a throw-away git repository, commits a clean
    /// settings file and then one that references the dev pipeline asset, and runs the real script against each commit.
    /// </summary>
    public sealed class SettingsNoiseDevToolsGuidTests
    {
        private const string DevPipelineMeta = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset.meta";
        private const string ShippedPipelineMeta = "Assets/IdleFactory/Rendering/IdleFactoryURP.asset.meta";

        private string repo;

        [SetUp]
        public void SetUp()
        {
            repo = Path.Combine(Path.GetTempPath(), "t626-noise-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(repo, "ProjectSettings"));
            Run("git", repo, "init -q");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                foreach (var file in Directory.GetFiles(repo, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(repo, true);
            }
            catch (IOException)
            {
                // A temp folder that a scanner still holds is left for the OS temp cleanup.
            }
        }

        private static string GuidOf(string metaPath)
        {
            var match = Regex.Match(File.ReadAllText(metaPath), @"(?m)^guid:\s*([0-9a-f]{32})");
            Assert.That(match.Success, Is.True, metaPath);
            return match.Groups[1].Value;
        }

        private static (int code, string output) Run(string file, string directory, string arguments)
        {
            var info = new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = directory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var process = Process.Start(info))
            {
                var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
                process.WaitForExit();
                return (process.ExitCode, output);
            }
        }

        private void Commit(string settingsFile, string body, string message)
        {
            File.WriteAllText(Path.Combine(repo, "ProjectSettings", settingsFile), body);
            Assert.That(Run("git", repo, "add -A").code, Is.Zero);
            var commit = Run("git", repo, "-c user.name=t626 -c user.email=t626@example.invalid commit -q -m " + message);
            Assert.That(commit.code, Is.Zero, commit.output);
        }

        private (int code, string output) Check()
        {
            var script = Path.GetFullPath("scripts/check-settings-noise.ps1");
            return Run("powershell", repo, "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -Commit HEAD");
        }

        private static string Settings(string pipelineGuid) =>
            "%YAML 1.1\nQualitySettings:\n  m_Name: QualitySettings\n  customRenderPipeline: " + (pipelineGuid == null ? "{fileID: 0}" : "{fileID: 11400000, guid: " + pipelineGuid + ", type: 2}") + "\n";

        [TestCase("QualitySettings.asset")]
        [TestCase("GraphicsSettings.asset")]
        public void ACommitThatAssignsTheDevPipelineAssetToTheSettingsFileIsFlagged(string file)
        {
            Commit(file, Settings(null), "baseline");
            Commit(file, Settings(GuidOf(DevPipelineMeta)), "assign-dev-pipeline");
            var (code, output) = Check();
            Assert.That(code, Is.EqualTo(1), output);
            Assert.That(output, Does.Contain("devtools-asset-reference"));
            Assert.That(output, Does.Contain("F007C_UniversalURP.asset"), "the finding names the asset");
        }

        [Test]
        public void ACommitThatAssignsAPrototypeAssetIsFlaggedToo()
        {
            Commit("QualitySettings.asset", Settings(null), "baseline");
            Commit("QualitySettings.asset", Settings(GuidOf("Assets/IdleFactory/Art/F007/Prototype/C/Rendering/F007CMinerToon.mat.meta")), "assign-prototype");
            var (code, output) = Check();
            Assert.That(code, Is.EqualTo(1), output);
            Assert.That(output, Does.Contain("Prototype/C/Rendering/F007CMinerToon.mat"));
        }

        [Test]
        public void ControlTheShippedPipelineAssetAndAnUnchangedReferenceAreNotFlagged()
        {
            Commit("QualitySettings.asset", Settings(null), "baseline");
            Commit("QualitySettings.asset", Settings(GuidOf(ShippedPipelineMeta)), "assign-shipped-pipeline");
            var (code, output) = Check();
            Assert.That(code, Is.Zero, output);
            Assert.That(output, Does.Contain("Settings noise check: OK"));

            // An unrelated later edit of a file that already referenced the dev asset is not a new introduction of it (the finding is the commit that introduces it).
            Commit("QualitySettings.asset", Settings(GuidOf(DevPipelineMeta)), "introduce");
            Commit("QualitySettings.asset", Settings(GuidOf(DevPipelineMeta)).Replace("QualitySettings\n", "QualitySettings # edited\n"), "touch");
            Assert.That(Check().code, Is.Zero, "the same dev GUID before and after is unchanged");
        }
    }
}

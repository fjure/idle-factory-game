using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Editor;
using NUnit.Framework;
using UnityEditor;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T647 (C-spike finding F9, safeguard S4; T626 reuses it): a dev build path fails closed when a DevTools component of a dev scene has no class in the editor domain, instead of
    /// building a player scene that holds a missing script. The check reads the script references of the scene file. The positive and negative cases use fakes; the real-project cases use the
    /// scenes and the editor domain this run compiles with.
    /// </summary>
    public sealed class DevSceneScriptCheckTests
    {
        private const string DevGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string OtherGuid = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string LostGuid = "cccccccccccccccccccccccccccccccc";
        private const string DevPath = "Assets/IdleFactory/DevTools/FirstMachineShowcase.cs";
        private const string RuntimePath = "Assets/IdleFactory/Unity/Presentation/World/LayeredMachineView.cs";

        private static string Scene(params string[] guids) =>
            "%YAML 1.1\n" + string.Concat(guids.Select(g => "--- !u!114 &1\nMonoBehaviour:\n  m_Script: {fileID: 11500000, guid: " + g + ", type: 3}\n"));

        private static string PathOf(string guid) =>
            guid == DevGuid ? DevPath : guid == OtherGuid ? RuntimePath : string.Empty;

        [Test]
        public void ADevToolsScriptWhoseClassResolvesIsFine()
        {
            var problems = DevSceneScriptCheck.FindUnresolved(Scene(DevGuid, OtherGuid), PathOf, path => true);
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void ADevToolsScriptWithoutAClassInTheEditorDomainIsReported()
        {
            var problems = DevSceneScriptCheck.FindUnresolved(Scene(DevGuid, OtherGuid), PathOf, path => path != DevPath);
            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Guid, Is.EqualTo(DevGuid));
            Assert.That(problems[0].AssetPath, Is.EqualTo(DevPath));
            Assert.That(problems[0].Reason, Does.Contain("editor domain"));
        }

        [Test]
        public void AScriptReferenceWithoutAnAssetIsAMissingScript()
        {
            var problems = DevSceneScriptCheck.FindUnresolved(Scene(LostGuid), PathOf, path => true);
            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].AssetPath, Is.Empty);
            Assert.That(problems[0].Reason, Does.Contain("no script asset"));
        }

        [Test]
        public void ARuntimeScriptOutsideDevToolsIsNotJudgedByTheEditorDomainAndAGuidIsReportedOnce()
        {
            Assert.That(DevSceneScriptCheck.FindUnresolved(Scene(OtherGuid), PathOf, path => false), Is.Empty);
            Assert.That(DevSceneScriptCheck.FindUnresolved(Scene(DevGuid, DevGuid, DevGuid), PathOf, path => false).Count, Is.EqualTo(1));
            Assert.That(DevSceneScriptCheck.FindUnresolved("m_Name: nothing\n", PathOf, path => false), Is.Empty);
        }

        [Test]
        public void AssertResolvableStopsTheBuildWithAClearErrorNamingTheSceneTheScriptAndTheFix()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => DevSceneScriptCheck.AssertResolvable(
                new[] { "Assets/IdleFactory/DevTools/Scenes/Demo.unity" }, path => Scene(DevGuid), PathOf, path => false));
            Assert.That(exception.Message, Does.Contain("Demo.unity"));
            Assert.That(exception.Message, Does.Contain(DevPath));
            Assert.That(exception.Message, Does.Contain("IDLEFACTORY_DEV"));
            Assert.That(exception.Message, Does.Contain("csc.rsp"));
            Assert.That(exception.Message, Does.Contain("never commit"));
        }

        [Test]
        public void AssertResolvablePassesWhenEverySceneResolves()
        {
            Assert.DoesNotThrow(() => DevSceneScriptCheck.AssertResolvable(
                new[] { "a.unity", "b.unity" }, path => Scene(DevGuid, OtherGuid), PathOf, path => true));
        }

        [Test]
        public void TheBuildPathRunsTheCheckOverEveryDevOnlyScene()
        {
            var scenes = PlatformBuildCommands.BuildScenes(new[] { PlatformBuildCommands.DevToolsDefine });
            Assert.That(PlatformBuildCommands.DevOnlyScenes(scenes), Is.EqualTo(new[] { PlatformBuildCommands.DevLookProfilesScenePath, PlatformBuildCommands.DevFirstMachinesScenePath }));
            Assert.That(PlatformBuildCommands.DevOnlyScenes(PlatformBuildCommands.BuildScenes(null)), Is.Empty, "a release build has no dev-only scene and so no check");
            var source = File.ReadAllText("Assets/IdleFactory/Editor/PlatformBuildCommands.cs");
            Assert.That(source, Does.Contain("DevSceneScriptCheck.AssertResolvable(DevOnlyScenes(scenes))"), "Run asserts the dev scenes before BuildPlayer");
            Assert.That(source.IndexOf("DevSceneScriptCheck.AssertResolvable", StringComparison.Ordinal), Is.LessThan(source.IndexOf("BuildPipeline.BuildPlayer(new BuildPlayerOptions", StringComparison.Ordinal)));
        }

        [Test]
        public void TheSpikeBuildPathAssertsItsSceneBeforeBuildPlayerToo()
        {
            // S4 (C-spike): F007CSpikeAssets.BuildAndroidSpike also passes IDLEFACTORY_DEV to BuildPlayer, so it asserts its scene first.
            var source = File.ReadAllText("Assets/IdleFactory/DevTools/Editor/F007CSpikeAssets.cs");
            var check = source.IndexOf("DevSceneScriptCheck.AssertResolvable(new[] { ScenePath })", StringComparison.Ordinal);
            Assert.That(check, Is.GreaterThan(0), "the spike build asserts its scene");
            Assert.That(check, Is.LessThan(source.IndexOf("BuildPipeline.BuildPlayer(new BuildPlayerOptions", StringComparison.Ordinal)));
        }

        [Test]
        public void EveryBuildPlayerCallThatCanCarryTheDevToolsDefineAssertsItsDevScenesFirst()
        {
            // Every non-test source with a BuildPlayer call is listed here with what it does about the DevTools define. A new BuildPlayer site fails this test until it is added with its answer.
            var sites = Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .Where(path => !path.Contains("/Tests/"))
                .Where(path => File.ReadAllText(path).Contains("BuildPipeline.BuildPlayer("))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.That(sites, Is.EqualTo(new[]
            {
                "Assets/IdleFactory/DevTools/Editor/F007CSpikeAssets.cs",
                "Assets/IdleFactory/Editor/F006EmulatorCaptureBuild.cs",
                "Assets/IdleFactory/Editor/PlatformBuildCommands.cs",
            }), "a new BuildPlayer call site must be added here with its fail-closed answer for the DevTools define");
            foreach (var path in new[] { "Assets/IdleFactory/DevTools/Editor/F007CSpikeAssets.cs", "Assets/IdleFactory/Editor/PlatformBuildCommands.cs" })
            {
                var source = File.ReadAllText(path);
                Assert.That(source.IndexOf("DevSceneScriptCheck.AssertResolvable", StringComparison.Ordinal), Is.GreaterThan(0), path);
                Assert.That(source.IndexOf("DevSceneScriptCheck.AssertResolvable", StringComparison.Ordinal), Is.LessThan(source.IndexOf("BuildPipeline.BuildPlayer(new BuildPlayerOptions", StringComparison.Ordinal)), path);
            }

            var capture = File.ReadAllText("Assets/IdleFactory/Editor/F006EmulatorCaptureBuild.cs");
            Assert.That(capture, Does.Not.Contain("DevToolsDefine"), "the T562 capture build never passes the DevTools define");
            Assert.That(capture, Does.Not.Contain("\"IDLEFACTORY_DEV\""));
        }

        [Test]
        public void TheGles3DevApkEntryCarriesTheDevToolsDefineAndTheOtherGles3EntriesDoNot()
        {
            var source = File.ReadAllText("Assets/IdleFactory/Editor/PlatformBuildCommands.cs");
            Assert.That(typeof(PlatformBuildCommands).GetMethod("BuildAndroidArm64DevelopmentGles3DevTools"), Is.Not.Null);
            Assert.That(source, Does.Contain("BuildAndroidArm64DevelopmentGles3(output, profilerAutoconnect, DevToolsDefines)"), "the dev entry passes the define");
            Assert.That(source, Does.Contain("BuildAndroidArm64DevelopmentGles3(output, profilerAutoconnect, null)"), "the existing GLES3 entries stay free of the define");
            Assert.That(PlatformBuildCommands.AndroidDevelopmentBuildOptions(false) & UnityEditor.BuildOptions.ConnectWithProfiler, Is.EqualTo((UnityEditor.BuildOptions)0), "-noProfilerAutoconnect omits the profiler connection");
        }

        [Test]
        public void TheRealDevScenesHoldOnlyScriptsThatExistAndTheirDevToolsTypesResolveWhenTheEditorDomainHasTheDefine()
        {
            var devDefined = false;
#if IDLEFACTORY_DEV
            devDefined = true;
#endif
            foreach (var scene in new[] { PlatformBuildCommands.DevLookProfilesScenePath, PlatformBuildCommands.DevFirstMachinesScenePath })
            {
                Assert.That(File.Exists(scene), Is.True, scene);
                var unresolved = DevSceneScriptCheck.FindUnresolvedInScene(scene);
                if (devDefined)
                {
                    Assert.That(unresolved, Is.Empty, scene + ": " + string.Join("; ", unresolved));
                }
                else
                {
                    // Without the define the editor domain has no DevTools types, so the check must report them: that is the F9 failure this test proves the check can see.
                    Assert.That(unresolved.Any(u => u.AssetPath.StartsWith(DevSceneScriptCheck.DevToolsFolder, StringComparison.Ordinal)), Is.True,
                        scene + " holds a DevTools component, which does not resolve without IDLEFACTORY_DEV");
                    Assert.That(unresolved.All(u => !string.IsNullOrEmpty(u.AssetPath)), Is.True, "no GUID without an asset: " + string.Join("; ", unresolved));
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T615 (contracts/look-profile.md rule 4, ARCH-1, QA-3): a source-level guard for the isolation of prototype art and prototype look profiles. It reads the checked-out
    /// project files, by path and by GUID, and complements the AssetDatabase-based <see cref="LookProfileIsolationTests"/> and the build-report check of
    /// <c>scripts/check-release-build.ps1</c>:
    /// <list type="bullet">
    /// <item>no asset, no script and no assembly definition outside DevTools names a path under <c>Art/F007/Prototype/</c> or carries the GUID of a prototype file;</item>
    /// <item>a prototype look profile (<c>isPrototype: 1</c>) is referenced by DevTools only; prototype art only by prototype assets and DevTools;</item>
    /// <item>nothing prototype sits under a <c>Resources</c> or <c>StreamingAssets</c> folder, and the prototype art folder holds no code.</item>
    /// </list>
    /// Editor tooling and tests are not part of a player build and may name the paths. The scanner takes the project root, so each rule is proved against a synthetic
    /// project with a violation as well as against the real one.
    /// </summary>
    public sealed class PrototypeReferenceGuardTests
    {
        private const string PrototypeRoot = "Assets/IdleFactory/Art/F007/Prototype/";
        private const string PathMarker = "Art/F007/Prototype";
        private const string DevToolsRoot = "Assets/IdleFactory/DevTools/";

        // Directories whose files are not part of any player build.
        private static readonly string[] ToolingRoots = { "Assets/IdleFactory/Editor/", "Assets/IdleFactory/Tests/" };

        private static readonly string[] ScannedExtensions =
        {
            ".unity", ".prefab", ".asset", ".mat", ".controller", ".overrideController", ".anim", ".playable", ".spriteatlas", ".spriteatlasv2",
            ".asmdef", ".asmref", ".shadergraph", ".shadersubgraph", ".json", ".txt", ".uxml", ".uss", ".cs",
        };

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        [Test]
        public void NoAssetOrAssemblyOutsideDevToolsReferencesPrototypeArtOrAPrototypeProfile()
        {
            var violations = FindViolations(ProjectRoot);
            Assert.That(violations, Is.Empty, string.Join("\n", violations));
        }

        [Test]
        public void ARealProjectGuardHasSomethingToGuard()
        {
            // The guard is not vacuous: the dev-only holder scene exists, so the DevTools carve-out is exercised against a real file.
            Assert.That(File.Exists(Path.Combine(ProjectRoot, "Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity")), Is.True);
        }

        // ---- N1 (T609 architect finding, look-profile rule 4): the shipped default is named by the shipped presentation settings ---------------

        [Test]
        public void TheShippedSceneNamesTheF007CProfileAssetOnTheBootstrap()
        {
            const string assetPath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
            var guid = GuidOf(File.ReadAllText(Path.Combine(ProjectRoot, assetPath + ".meta")));
            Assert.That(guid, Is.Not.Null);
            var scene = File.ReadAllText(Path.Combine(ProjectRoot, "Assets/IdleFactory/Scenes/CoreGameFoundation.unity"));
            Assert.That(scene, Does.Contain("shippedLookProfile: {fileID: 11400000, guid: " + guid + ", type: 2}"),
                "CoreGameFoundationBootstrap.shippedLookProfile is wired to Art/F007/Profiles/F007-C.asset (through Unity tooling)");
        }

        [Test]
        public void TheBootstrapSerializesTheShippedProfileAndFailsClosedWhenItIsMissing()
        {
            var field = typeof(IdleFactory.Unity.Bootstrap.CoreGameFoundationBootstrap).GetField("shippedLookProfile",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            Assert.That(field.FieldType, Is.EqualTo(typeof(IdleFactory.Unity.Presentation.Look.LookProfile)));
            Assert.That(field.GetCustomAttributes(typeof(SerializeField), false), Is.Not.Empty);

            var source = File.ReadAllText(Path.Combine(ProjectRoot, "Assets/IdleFactory/Unity/Bootstrap/CoreGameFoundationBootstrap.cs"));
            Assert.That(source, Does.Contain("\"presentation.lookprofile.missing\""));
            Assert.That(source, Does.Not.Contain("CreateF006"), "the start-up path composes no in-memory F006 profile");
        }

        [Test]
        public void ASyntheticCleanProjectHasNoViolation()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Sprite.png.meta", Meta("11111111111111111111111111111111"));
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Profile.asset", Profile(prototype: true, "11111111111111111111111111111111"));
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Profile.asset.meta", Meta("22222222222222222222222222222222"));
                project.Write("Assets/IdleFactory/DevTools/Scenes/Holder.unity", "profiles:\n- {fileID: 11400000, guid: 22222222222222222222222222222222, type: 2}\n");
                project.Write("Assets/IdleFactory/Scenes/Main.unity", "m_Name: Main\n");
                project.Write("Assets/IdleFactory/Editor/Tool.cs", "const string P = \"Assets/IdleFactory/Art/F007/Prototype/A\";\n");
                Assert.That(FindViolations(project.Root), Is.Empty);
            }
        }

        [Test]
        public void ASceneOutsideDevToolsThatNamesAPrototypeGuidOrPathIsFlagged()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Sprite.png.meta", Meta("11111111111111111111111111111111"));
                project.Write("Assets/IdleFactory/Scenes/Main.unity", "sprite: {fileID: 21300000, guid: 11111111111111111111111111111111, type: 3}\n");
                project.Write("Assets/IdleFactory/Scenes/Other.prefab", "path: Assets/IdleFactory/Art/F007/Prototype/A/Sprite.png\n");
                var violations = FindViolations(project.Root);
                Assert.That(violations.Count, Is.EqualTo(2), string.Join("\n", violations));
                Assert.That(violations.Any(v => v.Contains("Main.unity")), Is.True);
                Assert.That(violations.Any(v => v.Contains("Other.prefab")), Is.True);
            }
        }

        [Test]
        public void ARuntimeScriptOrAssemblyDefinitionThatNamesThePrototypePathIsFlagged()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Unity/Loader.cs", "var p = \"Assets/IdleFactory/Art/F007/Prototype/B/x\";\n");
                project.Write("Assets/IdleFactory/Unity/Thing.asmdef", "{ \"name\": \"Thing\", \"references\": [\"GUID:11111111111111111111111111111111\"] }\n");
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Sprite.png.meta", Meta("11111111111111111111111111111111"));
                var violations = FindViolations(project.Root);
                Assert.That(violations.Any(v => v.Contains("Loader.cs")), Is.True, string.Join("\n", violations));
                Assert.That(violations.Any(v => v.Contains("Thing.asmdef")), Is.True, string.Join("\n", violations));
            }
        }

        [Test]
        public void APrototypeProfileReferencedOutsideDevToolsIsFlagged()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Profiles/B.asset", Profile(prototype: true));
                project.Write("Assets/IdleFactory/Art/F007/Profiles/B.asset.meta", Meta("33333333333333333333333333333333"));
                project.Write("Assets/IdleFactory/Scenes/Main.unity", "profile: {fileID: 11400000, guid: 33333333333333333333333333333333, type: 2}\n");
                var violations = FindViolations(project.Root);
                Assert.That(violations.Any(v => v.Contains("Main.unity") && v.Contains("prototype look profile")), Is.True, string.Join("\n", violations));
            }
        }

        [Test]
        public void AShippedProfileThatIsNotAPrototypeMayBeReferencedAnywhere()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Profiles/F006.asset", Profile(prototype: false));
                project.Write("Assets/IdleFactory/Art/F007/Profiles/F006.asset.meta", Meta("44444444444444444444444444444444"));
                project.Write("Assets/IdleFactory/Scenes/Main.unity", "profile: {fileID: 11400000, guid: 44444444444444444444444444444444, type: 2}\n");
                Assert.That(FindViolations(project.Root), Is.Empty);
            }
        }

        [Test]
        public void PrototypeAssetsUnderResourcesOrStreamingAssetsAreFlagged()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Resources/Sprite.png", "x");
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Resources/Sprite.png.meta", Meta("55555555555555555555555555555555"));
                project.Write("Assets/IdleFactory/Resources/F007/Profile.asset", Profile(prototype: true));
                project.Write("Assets/IdleFactory/Resources/F007/Profile.asset.meta", Meta("66666666666666666666666666666666"));
                project.Write("Assets/StreamingAssets/Art/F007/Prototype/atlas.bytes", "x");
                var violations = FindViolations(project.Root);
                Assert.That(violations.Count(v => v.Contains("Resources") || v.Contains("StreamingAssets")), Is.GreaterThanOrEqualTo(3), string.Join("\n", violations));
            }
        }

        [Test]
        public void ThePrototypeArtFolderHoldsNoCode()
        {
            using (var project = new SyntheticProject())
            {
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/Helper.cs", "class Helper {}\n");
                project.Write("Assets/IdleFactory/Art/F007/Prototype/A/A.asmdef", "{ \"name\": \"A\" }\n");
                var violations = FindViolations(project.Root);
                Assert.That(violations.Count(v => v.Contains("holds code")), Is.EqualTo(2), string.Join("\n", violations));
            }
        }

        // ---- scanner ------------------------------------------------------------------------------------------------------------------

        /// <summary>The violations of the isolation rules in the project at <paramref name="root"/> (empty when the project is clean).</summary>
        internal static List<string> FindViolations(string root)
        {
            var violations = new List<string>();
            var assets = Path.Combine(root, "Assets");
            if (!Directory.Exists(assets))
            {
                return violations;
            }

            var files = Directory.GetFiles(assets, "*", SearchOption.AllDirectories)
                .Select(path => Relative(root, path))
                .ToArray();

            // The identity of the prototype side: GUIDs of every file under the prototype art folder, and of every look profile with isPrototype: 1.
            var artGuids = new Dictionary<string, string>(StringComparer.Ordinal);
            var profileGuids = new Dictionary<string, string>(StringComparer.Ordinal);
            var prototypeProfiles = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in files.Where(f => f.EndsWith(".meta", StringComparison.Ordinal)))
            {
                var asset = file.Substring(0, file.Length - ".meta".Length);
                var guid = GuidOf(File.ReadAllText(Path.Combine(root, file)));
                if (guid == null)
                {
                    continue;
                }

                if (asset.StartsWith(PrototypeRoot, StringComparison.Ordinal))
                {
                    artGuids[guid] = asset;
                }
            }

            foreach (var file in files.Where(f => f.EndsWith(".asset", StringComparison.Ordinal)))
            {
                var text = File.ReadAllText(Path.Combine(root, file));
                if (!IsPrototypeProfile(text))
                {
                    continue;
                }

                prototypeProfiles.Add(file);
                var metaPath = Path.Combine(root, file + ".meta");
                var guid = File.Exists(metaPath) ? GuidOf(File.ReadAllText(metaPath)) : null;
                if (guid != null)
                {
                    profileGuids[guid] = file;
                }
            }

            // Rule: nothing prototype under Resources or StreamingAssets; the prototype art folder holds no code.
            foreach (var file in files)
            {
                var inLoadedFolder = InFolder(file, "Resources") || InFolder(file, "StreamingAssets");
                var prototypeFile = file.StartsWith(PrototypeRoot, StringComparison.Ordinal) || file.Contains(PathMarker) || prototypeProfiles.Contains(file);
                if (inLoadedFolder && prototypeFile && !file.EndsWith(".meta", StringComparison.Ordinal))
                {
                    violations.Add(file + " is a prototype asset under a Resources or StreamingAssets folder (ARCH-1)");
                }

                if (file.StartsWith(PrototypeRoot, StringComparison.Ordinal)
                    && (file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".asmdef", StringComparison.Ordinal) || file.EndsWith(".asmref", StringComparison.Ordinal)))
                {
                    violations.Add(file + " holds code or an assembly definition inside the prototype art folder");
                }
            }

            // Rule: references by path and by GUID.
            foreach (var file in files)
            {
                if (file.EndsWith(".meta", StringComparison.Ordinal)
                    || !ScannedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)
                    || file.StartsWith(DevToolsRoot, StringComparison.Ordinal)
                    || file.StartsWith(PrototypeRoot, StringComparison.Ordinal)
                    || ToolingRoots.Any(tooling => file.StartsWith(tooling, StringComparison.Ordinal)))
                {
                    continue;
                }

                var text = File.ReadAllText(Path.Combine(root, file));
                var isPrototypeProfile = prototypeProfiles.Contains(file);
                if (text.Contains(PathMarker) && !isPrototypeProfile)
                {
                    violations.Add(file + " names the prototype art path (" + PathMarker + ")");
                }

                foreach (var pair in profileGuids)
                {
                    if (text.Contains(pair.Key))
                    {
                        violations.Add(file + " references the prototype look profile " + pair.Value + " (only DevTools may)");
                    }
                }

                if (isPrototypeProfile)
                {
                    continue; // a prototype profile points at prototype art by design
                }

                foreach (var pair in artGuids)
                {
                    if (text.Contains(pair.Key))
                    {
                        violations.Add(file + " references prototype art " + pair.Value + " (only prototype assets and DevTools may)");
                    }
                }
            }

            return violations;
        }

        private static bool IsPrototypeProfile(string text) =>
            text.Contains("LookProfile") && Regex.IsMatch(text, @"(?m)^\s*isPrototype:\s*1\s*$");

        private static string GuidOf(string meta)
        {
            var match = Regex.Match(meta, @"(?m)^guid:\s*([0-9a-f]{32})");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static bool InFolder(string path, string folder) =>
            ("/" + path).IndexOf("/" + folder + "/", StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Relative(string root, string path) =>
            path.Substring(root.TrimEnd('\\', '/').Length).TrimStart('\\', '/').Replace('\\', '/');

        private static string Meta(string guid) => "fileFormatVersion: 2\nguid: " + guid + "\n";

        private static string Profile(bool prototype, string referencedGuid = null) =>
            "MonoBehaviour:\n  m_EditorClassIdentifier: IdleFactory.Unity::IdleFactory.Unity.Presentation.Look.LookProfile\n  id: F007-A\n  isPrototype: "
            + (prototype ? "1" : "0") + "\n" + (referencedGuid == null ? string.Empty : "  sprite: {fileID: 21300000, guid: " + referencedGuid + ", type: 3}\n");

        private sealed class SyntheticProject : IDisposable
        {
            public SyntheticProject()
            {
                Root = Path.Combine(Path.GetTempPath(), "idlefactory-prototype-guard-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.Combine(Root, "Assets"));
            }

            public string Root { get; }

            public void Write(string relativePath, string content)
            {
                var path = Path.Combine(Root, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, content);
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(Root, true);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}

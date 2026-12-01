using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;

namespace IdleFactory.Editor
{
    /// <summary>
    /// Fail-closed check for dev-only scenes (F007 T647; C-spike finding F9, safeguard S4). <c>extraScriptingDefines</c> compiles <c>IdleFactory.DevTools</c> into the player, but a scene is
    /// serialized from the editor domain. When the editor domain lacks <c>IDLEFACTORY_DEV</c>, a DevTools component in the scene has no class there, and the player scene holds a missing script
    /// ("The referenced script on this Behaviour is missing!"): the first spike APK on the Pixel showed only the DevTools overlay. This check reads the script references of the scene file and
    /// reports every one that does not resolve to a class: a GUID that no asset has (a missing script), and a script under <c>Assets/IdleFactory/DevTools/</c> whose <c>MonoScript</c> has no
    /// class in this domain. A dev build path calls <see cref="AssertResolvable"/> and stops with a clear error instead of relying on a hand-placed <c>Assets/csc.rsp</c>; the build
    /// never writes that file (adding a define needs a recompile). T626 reuses it for every dev build path (S4). It inspects the scene files themselves: a DevTools component inside a nested
    /// prefab instance or a prefab asset that a scene references is not read (no dev scene has one today; a dev scene that gets one must extend this check).
    /// </summary>
    public static class DevSceneScriptCheck
    {
        public const string DevToolsFolder = "Assets/IdleFactory/DevTools/";

        private static readonly Regex ScriptReference = new Regex(@"m_Script:\s*\{fileID:\s*11500000,\s*guid:\s*(?<guid>[0-9a-f]{32}),", RegexOptions.Compiled);

        /// <summary>One script reference of a scene that does not resolve: the GUID, the asset path it maps to (empty when none) and why.</summary>
        public readonly struct Unresolved
        {
            public Unresolved(string guid, string assetPath, string reason)
            {
                Guid = guid;
                AssetPath = assetPath;
                Reason = reason;
            }

            public string Guid { get; }

            public string AssetPath { get; }

            public string Reason { get; }

            public override string ToString() => (string.IsNullOrEmpty(AssetPath) ? "guid " + Guid : AssetPath) + " (" + Reason + ")";
        }

        /// <summary>
        /// The script references of <paramref name="sceneText"/> that do not resolve. <paramref name="guidToPath"/> maps a GUID to its asset path (empty for none) and
        /// <paramref name="classResolves"/> tells whether the script at a path has a class in this domain. Only DevTools scripts are checked for a class; any GUID without an asset is reported.
        /// Pure, so a test drives it with fakes.
        /// </summary>
        public static List<Unresolved> FindUnresolved(string sceneText, Func<string, string> guidToPath, Func<string, bool> classResolves)
        {
            if (sceneText == null)
            {
                throw new ArgumentNullException(nameof(sceneText));
            }

            var result = new List<Unresolved>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match match in ScriptReference.Matches(sceneText))
            {
                var guid = match.Groups["guid"].Value;
                if (!seen.Add(guid))
                {
                    continue;
                }

                var path = guidToPath(guid) ?? string.Empty;
                if (path.Length == 0)
                {
                    result.Add(new Unresolved(guid, string.Empty, "no script asset has this GUID"));
                }
                else if (path.StartsWith(DevToolsFolder, StringComparison.Ordinal) && !classResolves(path))
                {
                    result.Add(new Unresolved(guid, path, "its type does not exist in the editor domain"));
                }
            }

            return result;
        }

        /// <summary>The unresolved script references of a scene file, resolved against this editor domain.</summary>
        public static List<Unresolved> FindUnresolvedInScene(string scenePath) =>
            FindUnresolved(File.ReadAllText(scenePath), AssetDatabase.GUIDToAssetPath, ClassResolves);

        private static bool ClassResolves(string scriptPath)
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            return script != null && script.GetClass() != null;
        }

        /// <summary>
        /// Throws when a scene of <paramref name="scenePaths"/> holds a script reference that does not resolve in this editor domain. The message says which scene and script, and that the
        /// editor domain needs <c>IDLEFACTORY_DEV</c> (a temporary, never committed <c>Assets/csc.rsp</c> with <c>-define:IDLEFACTORY_DEV</c>) before a dev build.
        /// </summary>
        public static void AssertResolvable(IEnumerable<string> scenePaths) =>
            AssertResolvable(scenePaths, path => File.ReadAllText(path), AssetDatabase.GUIDToAssetPath, ClassResolves);

        /// <summary>As <see cref="AssertResolvable(IEnumerable{string})"/> with the scene reader and the resolvers injected (a test passes fakes).</summary>
        public static void AssertResolvable(IEnumerable<string> scenePaths, Func<string, string> readScene, Func<string, string> guidToPath, Func<string, bool> classResolves)
        {
            var problems = new List<string>();
            foreach (var scenePath in scenePaths)
            {
                foreach (var unresolved in FindUnresolved(readScene(scenePath), guidToPath, classResolves))
                {
                    problems.Add(scenePath + ": " + unresolved);
                }
            }

            if (problems.Count > 0)
            {
                throw new InvalidOperationException(
                    "A dev scene holds a script that does not resolve in the editor domain, so the player scene would hold a missing script (C-spike F9). "
                    + "Compile the editor domain with IDLEFACTORY_DEV (a temporary Assets/csc.rsp containing -define:IDLEFACTORY_DEV; delete it afterwards and never commit it), then build again. "
                    + string.Join("; ", problems));
            }
        }
    }
}

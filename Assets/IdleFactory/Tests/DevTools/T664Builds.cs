using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T664 measurement build entry (dev-only): a Windows Mono development player with the DevTools define and deep-profiling support, for the allocation attribution run. It calls the
    /// repository's own private build step <c>PlatformBuildCommands.Run</c> by reflection, so the project-setting handling stays that of the shipped build entries. The output path comes
    /// from <c>IDLEFACTORY_T664_PLAYER_OUT</c> (the .exe path). Run with <c>-executeMethod IdleFactory.Tests.DevTools.T664Builds.BuildWindowsDeepProfile</c> and the temporary csc.rsp.
    /// </summary>
    public static class T664Builds
    {
        public static void BuildWindowsDeepProfile()
        {
            var output = Environment.GetEnvironmentVariable("IDLEFACTORY_T664_PLAYER_OUT");
            if (string.IsNullOrEmpty(output)) { Debug.LogError("IDLEFACTORY_T664_PLAYER_OUT is not set"); EditorApplication.Exit(2); return; }
            var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return Type.EmptyTypes; } }).First(t => t.FullName == "IdleFactory.Editor.PlatformBuildCommands");
            var run = type.GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string), typeof(BuildTarget), typeof(BuildOptions), typeof(Action), typeof(string[]) }, null);
            var ok = (bool)run.Invoke(null, new object[] { output, BuildTarget.StandaloneWindows64, BuildOptions.Development | BuildOptions.EnableDeepProfilingSupport, null, new[] { "IDLEFACTORY_DEV" } });
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}

using System.Collections;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// Gives a test a real screen shape. In the editor <see cref="Screen.SetResolution(int,int,bool)"/> does nothing, so a test that relied on it looked at one shape only: this sets the game view and proves
    /// that the size arrived. <see cref="Restore"/> goes into the tear-down.
    /// </summary>
    internal static class ScreenShape
    {
        private static Vector2Int? before;

        public static IEnumerator Set(int width, int height)
        {
            before ??= new Vector2Int(Screen.width, Screen.height);
            yield return Apply(width, height);
            Assert.That(new Vector2Int(Screen.width, Screen.height), Is.EqualTo(new Vector2Int(width, height)), "the screen shape under test");
        }

        /// <summary>Gives the interface the size it has on a device of this pixel density. The interface measures the PC again every now and then, and signs and buttons shrink with it, so that is switched off.</summary>
        public static void ApplyDensity(IdleFactory.Unity.UI.RunShellDocument shell, float dpi)
        {
            shell.AutoProbeDevice = false;
            shell.ApplyDeviceProfile(IdleFactory.Unity.Presentation.ShellDeviceProfile.Touch(Screen.width, Screen.height, dpi));
        }

        public static IEnumerator Restore()
        {
            if (before is { } size)
            {
                before = null;
                yield return Apply(size.x, size.y);
            }
        }

        private static IEnumerator Apply(int width, int height)
        {
#if UNITY_EDITOR
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "F007 " + width + "x" + height);
#else
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
#endif
            for (var i = 0; i < 30 && (Screen.width != width || Screen.height != height); i++)
            {
                yield return null;
            }
        }
    }
}

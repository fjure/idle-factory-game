using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEditor;

namespace IdleFactory.Tests.EditMode
{
    /// <summary>
    /// T058, reworked by T700 (F007 FR-011b, owner decision 2026-12-17): the game is portrait only. <c>IdleFactoryGameActivity</c> pins every
    /// orientation request to portrait, and the player settings lock portrait with auto-rotation off. These checks keep the entry activity,
    /// the custom main manifest and the orientation settings consistent, and guard that nobody re-enables rotation. The editor, desktop and
    /// the Windows test player keep a flexible window; they are not covered by player settings.
    /// </summary>
    public sealed class AndroidRuntimeRotationTests
    {
        private const string ActivityName = "com.idlefactory.player.IdleFactoryGameActivity";
        private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

        private static string ProjectPath(params string[] parts) =>
            Path.Combine(new[] { Directory.GetCurrentDirectory() }.Concat(parts).ToArray());

        [Test]
        public void CustomMainManifestLaunchesTheRotationActivity()
        {
            var manifest = XDocument.Load(ProjectPath("Assets", "Plugins", "Android", "AndroidManifest.xml"));
            var activities = manifest.Descendants("activity").ToArray();

            Assert.That(activities.Select(a => (string)a.Attribute(Android + "name")), Is.EqualTo(new[] { ActivityName }),
                "The custom main manifest must declare exactly the rotation activity.");

            var activity = activities[0];
            var metaData = activity.Elements("meta-data")
                .ToDictionary(m => (string)m.Attribute(Android + "name"), m => (string)m.Attribute(Android + "value"));
            Assert.That(metaData.TryGetValue("unityplayer.UnityActivity", out var unityActivity) ? unityActivity : null,
                Is.EqualTo("true"));
            Assert.That(metaData.TryGetValue("android.app.lib_name", out var libName) ? libName : null, Is.EqualTo("game"));
            Assert.That((string)activity.Attribute(Android + "theme"), Is.EqualTo("@style/BaseUnityGameActivityTheme"));

            var filter = activity.Element("intent-filter");
            Assert.That(filter, Is.Not.Null);
            Assert.That(filter.Elements("action").Select(a => (string)a.Attribute(Android + "name")),
                Does.Contain("android.intent.action.MAIN"));
            Assert.That(filter.Elements("category").Select(c => (string)c.Attribute(Android + "name")),
                Does.Contain("android.intent.category.LAUNCHER"));
        }

        [Test]
        public void TheActivityPinsEveryOrientationRequestToPortrait()
        {
            var source = File.ReadAllText(ProjectPath("Assets", "Plugins", "Android", "IdleFactoryGameActivity.java"));

            Assert.That(source, Does.Contain("package com.idlefactory.player;"));
            Assert.That(source, Does.Contain("class IdleFactoryGameActivity extends UnityPlayerGameActivity"));
            Assert.That(source, Does.Contain("public void setRequestedOrientation(int requestedOrientation)"));
            Assert.That(source, Does.Contain("super.setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT);"));
        }

        [Test]
        public void ApplicationEntryIsGameActivityOnly()
        {
            Assert.That(PlayerSettings.Android.applicationEntry, Is.EqualTo(AndroidApplicationEntry.GameActivity),
                "The custom main manifest declares only the GameActivity-based entry.");
        }

        [Test]
        public void ThePlayerSettingsLockPortraitAndNoLandscapeOrUpsideDownRotationIsAllowed()
        {
            // FR-011b: the Android build locks the screen orientation to portrait (portrait only, tablets included).
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait),
                "The default orientation is portrait, not auto rotation.");
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
        }

        [Test]
        public void TheSerializedSettingsDeclarePortraitWithAutoRotationOff()
        {
            var settings = File.ReadAllText(ProjectPath("ProjectSettings", "ProjectSettings.asset"));

            Assert.That(settings, Does.Contain("defaultScreenOrientation: 0"), "0 is Portrait; 4 would be auto rotation");
            Assert.That(settings, Does.Contain("allowedAutorotateToPortraitUpsideDown: 0"));
            Assert.That(settings, Does.Contain("allowedAutorotateToLandscapeRight: 0"));
            Assert.That(settings, Does.Contain("allowedAutorotateToLandscapeLeft: 0"));
        }

        [Test]
        public void InputSystemRemainsTheOnlyInputBackend()
        {
            var settings = File.ReadAllText(ProjectPath("ProjectSettings", "ProjectSettings.asset"));

            Assert.That(settings, Does.Contain("activeInputHandler: 1"),
                "R09 selects the Input System only; the portrait lock must not depend on the legacy Input Manager.");
        }
    }
}

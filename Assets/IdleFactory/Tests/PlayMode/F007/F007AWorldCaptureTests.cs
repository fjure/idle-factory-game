#if UNITY_EDITOR
using System.Collections;
using System.IO;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T619 evidence capture (editor only, not a gate): renders the F007-A world over the saved A profile asset (its real catalog, the dense pitch, the site view) to
    /// <c>test-results/t619-shots/</c>: normal, stopped machines, reduced motion and finish tier 1, plus the three development stages. The capture matrix (T629) is a separate task.
    /// </summary>
    public sealed class F007AWorldCaptureTests
    {
        private const int Width = 1280;
        private const int Height = 960;
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-A.asset";
        private static readonly string[] Machines = { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };

        private readonly System.Collections.Generic.List<Object> owned = new System.Collections.Generic.List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in owned)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            owned.Clear();
        }

        private static SlotVisual[] Visuals(bool running)
        {
            var state = running ? MachineVisualState.Running : MachineVisualState.Waiting;
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < 9
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Machines[i % Machines.Length], SlotGridModel.BadgeKeyOf(state), state.ToString(),
                        false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        private static string OutDir()
        {
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "test-results", "t619-shots");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private IEnumerator Shoot(string name, int stage, int tier, bool running, bool reduced)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
            var catalog = profile.SpriteCatalog;

            var layout = DenseLayouts.Shipped(3, profile.LayoutPitch);
            var gridHost = new GameObject("capture-grid");
            owned.Add(gridHost);
            var grid = gridHost.AddComponent<SlotGridView>();
            grid.Configure(catalog);
            grid.SetLayout(layout);
            var siteHost = new GameObject("capture-site");
            owned.Add(siteHost);
            var site = siteHost.AddComponent<SiteEnvironmentView>();
            site.Configure(catalog);
            site.Bind(grid);
            site.SetStage(stage);
            site.SetFinishTier(tier);
            grid.SetProjectedPixelsPerCell(48f);
            grid.Render(Visuals(running));

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point };
            target.Create();
            var cameraObject = new GameObject("capture-camera");
            owned.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Height / (2f * 48f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(17, 24, 39, 255);
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.targetTexture = target;
            camera.enabled = false;
            var centre = layout.DeckBounds.center;
            cameraObject.transform.position = new Vector3(Mathf.Round(centre.x * 48f) / 48f, Mathf.Round((centre.y + 1.2f) * 48f) / 48f, -10f);

            for (var i = 0; i < 3; i++)
            {
                grid.AdvanceFrames(i * 125L, reduced);
                yield return null;
            }

            grid.AdvanceFrames(1000, reduced);
            camera.Render();
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            texture.Apply(false);
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(OutDir(), name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(target);
        }

        [UnityTest]
        public IEnumerator CaptureTheAWorld()
        {
            yield return Shoot("a-normal-stage2", 2, 0, true, false);
            TearDown();
            yield return Shoot("a-stopped-stage2", 2, 0, false, false);
            TearDown();
            yield return Shoot("a-reduced-motion-stage2", 2, 0, true, true);
            TearDown();
            yield return Shoot("a-finish-tier1-stage2", 2, 1, true, false);
            TearDown();
            yield return Shoot("a-stage0", 0, 0, true, false);
            TearDown();
            yield return Shoot("a-stage1", 1, 0, true, false);
        }
    }
}
#endif

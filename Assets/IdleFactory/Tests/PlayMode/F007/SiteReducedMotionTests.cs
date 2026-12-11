#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T660 (FR-030, SC-010, brief section 3.5 risk "reduced-motion proof", brief section 6.2): the profile-aware reduced-motion proof of the site world and the machine meshes. The F006 class
    /// <c>ReducedMotionWorldTests</c> is unchanged and still proves the F006 deck; this class runs the same claim under F006 and under F007-C. Each case asks the T652 look-source fixture
    /// (<see cref="LookProfileUnderTest"/>) for its profile, and fails with a clear message when the requested profile is not the active one (no run under a silent fallback). The case then builds the world of that
    /// profile through the real world path: F006 draws the deck and the sprite machines, F007-C draws the mesh machines, the lamp pool and the lit floor of the site through <see cref="LookProfileWorldViews"/>.
    /// The 10 s window is simulated on the shared presentation clock (the same <c>SlotGridView.AdvanceFrames</c> call the animation clock makes once per update, in steps of 125 ms), so the cosmetic path under test
    /// is the real one and the test needs no wall time. Motion is searched in two ways. Structurally, a signature of everything that can move (every transform of every mesh model, its lamp level, the properties of its
    /// materials including the emissive intensity, the lights of the lamp pool, the site and deck renderers, every slot renderer, the effect pool) must be identical sample to sample. By pixel, the rendered frame must
    /// be identical to the first one. A control run with motion allowed proves that both detectors see motion, and that a stopped machine among running ones holds still even then.
    /// It runs in the editor Play Mode only (the profile assets and the mesh world need the editor), so it carries no StandalonePlayer category.
    /// </summary>
    public sealed class SiteReducedMotionTests
    {
        private const long StartMs = 4000;
        private const long StepMs = 125;
        private const long WindowMs = 10000;
        private const long PixelEveryMs = 250;
        private const int Width = 640;
        private const int Height = 480;
        private static readonly Color Background = new Color(0.07f, 0.09f, 0.15f, 1f);

        private static readonly SlotRendererRoleList Roles = new SlotRendererRoleList();

        private DeckTestRig rig;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private RenderPipelineAsset previousPipeline;
        private string profileId;
        private bool meshWorld;
        private SlotGridView grid;
        private FactoryWorldLayout layout;
        private FactoryDeckView deck;
        private SiteEnvironmentView site;
        private EffectPool pool;
        private Camera camera;
        private RenderTexture target;
        private Texture2D readback;
        private MachineVisualState[] states;
        private string[] keys;

        private sealed class SlotRendererRoleList
        {
            public readonly SlotGridView.SlotRendererRole[] All = ((SlotGridView.SlotRendererRole[])Enum.GetValues(typeof(SlotGridView.SlotRendererRole)))
                .Where(r => r != SlotGridView.SlotRendererRole.None).ToArray();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new DeckTestRig();
            previousApplier = LookRendererHook.Applier;
            previousPipeline = QualitySettings.renderPipeline;
            // The dev assembly registers the real renderer switch in a development build; this assembly plays the same hook, as the other F007-C suites do.
            LookRendererHook.Applier = (profile, log) =>
            {
                QualitySettings.renderPipeline = profile.WorldRendererAsset as RenderPipelineAsset;
                return QualitySettings.renderPipeline != null;
            };
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (target != null)
            {
                RenderTexture.active = null;
            }

            rig.Dispose();
            yield return null;
            LookRendererHook.Applier = previousApplier;
            QualitySettings.renderPipeline = previousPipeline;
            SpriteMaterialPolicy.Explicit = null;
            // The assembly-wide set-up fixture applies the requested profile of the run once; a case that applied another one puts the requested one back (as LookProfileUnderTestTests does).
            LookProfileUnderTest.Release();
            if (LookProfileUnderTest.Requested != null)
            {
                LookProfileUnderTest.Apply(LookProfileUnderTest.Requested);
            }
        }

        // ---------------------------------------------------------------------------------------------- the world of a profile

        private static MachineVisualState[] StatesOf(bool mesh) => mesh
            ? new[]
            {
                MachineVisualState.Running, MachineVisualState.Running, MachineVisualState.Running, MachineVisualState.Running,
                MachineVisualState.Waiting, MachineVisualState.Paused, MachineVisualState.MissingInput,
            }
            : new[]
            {
                MachineVisualState.Running, MachineVisualState.Running, MachineVisualState.Running, MachineVisualState.Running,
                MachineVisualState.Waiting, MachineVisualState.Waiting,
            };

        private static string[] KeysOf(bool mesh) => mesh
            ? new[]
            {
                MeshMachineCatalog.MinerKey, MeshMachineCatalog.SmelterKey, MeshMachineCatalog.PressKey, MeshMachineCatalog.AssemblerKey,
                MeshMachineCatalog.MinerKey, MeshMachineCatalog.PressKey, MeshMachineCatalog.SmelterKey,
            }
            : new[]
            {
                DeckTestRig.MinerKey, DeckTestRig.MinerKey, DeckTestRig.MinerKey, DeckTestRig.MinerKey, DeckTestRig.MinerKey, DeckTestRig.MinerKey,
            };

        private static bool IsRunning(MachineVisualState state) => state == MachineVisualState.Running;

        private static bool IsStopped(MachineVisualState state) => state == MachineVisualState.Waiting || state == MachineVisualState.MissingInput;

        private SlotVisual[] Visuals()
        {
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < states.Length
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, keys[i], SlotGridModel.BadgeKeyOf(states[i]), states[i].ToString(), false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        /// <summary>
        /// Asks the fixture for <paramref name="id"/>, fails loudly when it is not the active profile, and builds the world of that profile with reduced motion set to <paramref name="reduced"/> from the first frame.
        /// </summary>
        private void BuildWorld(string id, bool reduced)
        {
            profileId = id;
            LookProfileUnderTest.Apply(id);
            Assert.That(LookProfileUnderTest.ActiveId, Is.EqualTo(id),
                "T660: this case needs the look profile '" + id + "' but '" + LookProfileUnderTest.ActiveId + "' is active. A reduced-motion proof must never run under another profile (T652: no fallback to F006).");
            LookProfileUnderTest.AssertActive(id);
            var resolver = LookProfileUnderTest.Resolver;
            meshWorld = resolver.Active.DrawsMeshes;
            Assert.That(meshWorld, Is.EqualTo(id == LookProfile.PrototypeCId), "F007-C draws the mesh world and F006 does not");
            states = StatesOf(meshWorld);
            keys = KeysOf(meshWorld);

            if (meshWorld)
            {
                layout = DenseLayouts.Shipped(3, resolver.Active.LayoutPitch);
                grid = rig.NewGrid(resolver.ActiveCatalog, layout);
                var siteHost = new GameObject("t660-site");
                rig.Owned.Add(siteHost);
                site = siteHost.AddComponent<SiteEnvironmentView>();
                var views = new LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
                views.UseSiteView(site);
                views.Apply(resolver.Active, resolver.ActiveCatalog);
                Assert.That(views.MeshWorld, Is.Not.Null, "F007-C draws the mesh world (is the renderer hook applied?)");
                site.SetStage(2);
                site.SetFinishTier(1);
            }
            else
            {
                layout = LatticeLayoutBuilder.ShippedForColumns(3);
                var catalog = rig.Catalog();
                grid = rig.NewGrid(catalog, layout);
                deck = rig.NewDeck(catalog, rig.Settings(), grid);
                deck.SetStage(1);
            }

            grid.SetProjectedPixelsPerCell(24f);
            // The clock flag must be set before the first render: Render re-applies the last clock.
            grid.AdvanceFrames(StartMs, reduced);
            grid.Render(Visuals());

            pool = new EffectPool();
            pool.SetKindArt(EffectKind.CompletionPop, 6, 12);
            pool.SetKindArt(EffectKind.UpgradeGlint, 6, 12);
            pool.SetKindArt(EffectKind.Spark, 6, 12);
            pool.SetKindArt(EffectKind.Steam, 6, 12);
            pool.SetKindArt(EffectKind.BuildDust, 6, 12);
            pool.EnsureLocations(layout.LocationCount);
            pool.SetReducedMotion(reduced);
            pool.Advance(StartMs);

            target = new RenderTexture(Width, Height, 24) { name = "t660-world" };
            target.Create();
            rig.Owned.Add(target);
            var cameraObject = new GameObject("t660-camera");
            rig.Owned.Add(cameraObject);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(layout.Bounds.height, layout.Bounds.width * 1.4f) * 0.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.targetTexture = target;
            camera.enabled = false;
            var centre = layout.Bounds.center;
            cameraObject.transform.position = new Vector3(centre.x, centre.y, -10f);
            readback = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
            rig.Owned.Add(readback);

            for (var i = 0; i < states.Length; i++)
            {
                if (meshWorld)
                {
                    var view = grid.MeshViewOf(i);
                    Assert.That(view, Is.Not.Null, "slot " + i + " (" + keys[i] + ") draws as a mesh in F007-C");
                    Assert.That(view.IsConfigured, Is.True, view.Problem);
                }
                else
                {
                    Assert.That(grid.RendererOf(i, SlotGridView.SlotRendererRole.Machine).enabled, Is.True, "slot " + i + " draws its sprite machine in F006");
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- what can move: the structural signature

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static void V(StringBuilder sb, Vector3 v) => sb.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z));

        private static void Q(StringBuilder sb, Quaternion q) => sb.Append(F(q.x)).Append(',').Append(F(q.y)).Append(',').Append(F(q.z)).Append(',').Append(F(q.w));

        private static void C(StringBuilder sb, Color c) => sb.Append(F(c.r)).Append(',').Append(F(c.g)).Append(',').Append(F(c.b)).Append(',').Append(F(c.a));

        private static void AppendMaterial(StringBuilder sb, Material material)
        {
            if (material == null)
            {
                sb.Append("material:null\n");
                return;
            }

            sb.Append("material:").Append(material.name).Append(" queue=").Append(material.renderQueue);
            var shader = material.shader;
            for (var i = 0; i < shader.GetPropertyCount(); i++)
            {
                var name = shader.GetPropertyName(i);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        sb.Append(' ').Append(name).Append('=').Append(F(material.GetFloat(name)));
                        break;
                    case ShaderPropertyType.Int:
                        sb.Append(' ').Append(name).Append('=').Append(material.GetInteger(name));
                        break;
                    case ShaderPropertyType.Color:
                        sb.Append(' ').Append(name).Append('=');
                        C(sb, material.GetColor(name));
                        break;
                    case ShaderPropertyType.Vector:
                        sb.Append(' ').Append(name).Append('=');
                        var vector = material.GetVector(name);
                        sb.Append(F(vector.x)).Append(',').Append(F(vector.y)).Append(',').Append(F(vector.z)).Append(',').Append(F(vector.w));
                        break;
                }
            }

            sb.Append('\n');
        }

        private static void Tree(StringBuilder sb, Transform node, string path)
        {
            sb.Append("t ").Append(path).Append(node.name).Append(" active=").Append(node.gameObject.activeSelf).Append(" p=");
            V(sb, node.localPosition);
            sb.Append(" r=");
            Q(sb, node.localRotation);
            sb.Append(" s=");
            V(sb, node.localScale);
            sb.Append('\n');
            for (var i = 0; i < node.childCount; i++)
            {
                Tree(sb, node.GetChild(i), path + node.name + "/");
            }
        }

        private static void RendererState(StringBuilder sb, string label, Renderer renderer)
        {
            if (renderer == null)
            {
                sb.Append(label).Append(" null\n");
                return;
            }

            sb.Append(label).Append(" enabled=").Append(renderer.enabled).Append(" pos=");
            V(sb, renderer.transform.position);
            sb.Append(" scale=");
            V(sb, renderer.transform.localScale);
            sb.Append(" order=").Append(renderer.sortingOrder);
            if (renderer is SpriteRenderer sprite)
            {
                sb.Append(" sprite=").Append(sprite.sprite != null ? sprite.sprite.name : "none").Append(" color=");
                C(sb, sprite.color);
                sb.Append(" flip=").Append(sprite.flipX).Append(sprite.flipY);
            }

            sb.Append('\n');
        }

        /// <summary>The structural signature of one slot: its mesh model (F007-C) or its renderers (every role).</summary>
        private string SlotSignature(int slot)
        {
            var sb = new StringBuilder();
            sb.Append("== slot ").Append(slot).Append('\n');
            var view = grid.MeshViewOf(slot);
            if (view != null && view.IsConfigured)
            {
                sb.Append("pose carriage=").Append(F(view.CarriageS)).Append(" spin=").Append(F(view.SpinDegrees)).Append(" lamp=").Append(F(view.LampLevel)).Append('\n');
                Tree(sb, view.ModelRoot, string.Empty);
                foreach (var renderer in view.MeshRenderers)
                {
                    RendererState(sb, "mesh " + renderer.name, renderer);
                    foreach (var material in renderer.sharedMaterials)
                    {
                        AppendMaterial(sb, material);
                    }
                }

                AppendMaterial(sb, view.ToonMaterialInstance);
                RendererState(sb, "blob", view.BlobRenderer);
            }

            foreach (var role in Roles.All)
            {
                RendererState(sb, "role " + role, grid.RendererOf(slot, role));
            }

            return sb.ToString();
        }

        private string WorldSignature()
        {
            var sb = new StringBuilder();
            for (var slot = 0; slot < layout.LocationCount; slot++)
            {
                sb.Append(SlotSignature(slot));
            }

            sb.Append("== lights\n");
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.InstanceID))
            {
                sb.Append("light ").Append(light.name).Append(" enabled=").Append(light.enabled).Append(" type=").Append(light.type).Append(" intensity=").Append(F(light.intensity)).Append(" range=").Append(F(light.range)).Append(" color=");
                C(sb, light.color);
                sb.Append(" pos=");
                V(sb, light.transform.position);
                sb.Append(" rot=");
                Q(sb, light.transform.rotation);
                sb.Append('\n');
            }

            sb.Append("ambient ").Append(RenderSettings.ambientMode).Append(' ');
            C(sb, RenderSettings.ambientLight);
            sb.Append('\n');
            if (site != null)
            {
                sb.Append("== site ").Append(site.DrawnCount).Append('\n');
                foreach (var renderer in site.Renderers)
                {
                    RendererState(sb, "site " + renderer.name, renderer);
                    if (renderer.enabled)
                    {
                        AppendMaterial(sb, renderer.sharedMaterial);
                    }
                }
            }

            if (deck != null)
            {
                sb.Append("== deck\n");
                foreach (var renderer in deck.PropRenderers)
                {
                    RendererState(sb, "prop " + renderer.name, renderer);
                }
            }

            sb.Append("== effects active=").Append(pool.ActiveCount).Append(" draining=").Append(pool.DrainingCount).Append('\n');
            for (var i = 0; i < EffectPool.RendererCount; i++)
            {
                sb.Append("effect ").Append(i).Append(' ').Append(pool.StateOf(i)).Append(" frame=").Append(pool.FrameOf(i)).Append(" alpha=").Append(F(pool.AlphaOf(i))).Append('\n');
            }

            return sb.ToString();
        }

        private static string FirstDifference(string expected, string actual)
        {
            var a = expected.Split('\n');
            var b = actual.Split('\n');
            for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                var left = i < a.Length ? a[i] : "<end>";
                var right = i < b.Length ? b[i] : "<end>";
                if (!string.Equals(left, right, StringComparison.Ordinal))
                {
                    var slot = a.Take(i + 1).LastOrDefault(l => l.StartsWith("== ", StringComparison.Ordinal)) ?? "?";
                    return "after '" + slot + "': held [" + left + "] now [" + right + "]";
                }
            }

            return "no line differs";
        }

        // ---------------------------------------------------------------------------------------------- what is seen: the pixels

        private Color32[] Capture()
        {
            camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                readback.Apply(false);
                return readback.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private static int Changed(Color32[] first, Color32[] now)
        {
            var count = 0;
            for (var i = 0; i < first.Length; i++)
            {
                if (first[i].r != now[i].r || first[i].g != now[i].g || first[i].b != now[i].b)
                {
                    count++;
                }
            }

            return count;
        }

        private static int Drawn(Color32[] pixels)
        {
            var bg = (Color32)Background;
            return pixels.Count(p => Mathf.Abs(p.r - bg.r) + Mathf.Abs(p.g - bg.g) + Mathf.Abs(p.b - bg.b) > 6);
        }

        // ---------------------------------------------------------------------------------------------- static state cues

        /// <summary>The cue of every machine state, read from what is drawn: the lamp of a mesh machine (F007-C), the badge of a sprite machine (F006). It is part of the signature; this asserts what it must be.</summary>
        private void AssertStateCues(string when)
        {
            if (meshWorld)
            {
                for (var i = 0; i < states.Length; i++)
                {
                    var view = grid.MeshViewOf(i);
                    Assert.That(view.LampLevel, Is.EqualTo(MachineLampLevel.For(states[i])).Within(1e-5f), when + ": the lamp of slot " + i + " (" + states[i] + ") keeps its state level");
                    Assert.That(grid.MeshWorld.SlotLampLevel(i), Is.EqualTo(MachineLampLevel.For(states[i])).Within(1e-5f), when + ": the lamp pool level of slot " + i);
                }

                Assert.That(grid.MeshWorld.Lamps.ActiveCount, Is.GreaterThan(0), when + ": the lit lamps of the running machines still light the floor");
                Assert.That(grid.MeshViewOf(0).LampLevel, Is.GreaterThan(grid.MeshViewOf(4).LampLevel), when + ": a running machine reads lit and a stopped one dark");
            }
            else
            {
                var running = grid.RendererOf(0, SlotGridView.SlotRendererRole.Badge);
                var stopped = grid.RendererOf(4, SlotGridView.SlotRendererRole.Badge);
                // F006 rule (SlotRenderers: the running cue row is intentionally empty): a running machine shows no problem badge, a stopped one shows its badge.
                Assert.That(running.enabled, Is.False, when + ": a running machine shows no problem badge");
                Assert.That(stopped.enabled && stopped.sprite != null, Is.True, when + ": the stopped machine keeps its state badge drawn");
            }
        }

        // ---------------------------------------------------------------------------------------------- the 10 s window

        private IEnumerator Settle(long atMs, bool reduced)
        {
            for (var i = 0; i < 3; i++)
            {
                grid.AdvanceFrames(atMs, reduced);
                pool.Advance(atMs);
                yield return null;
            }
        }

        private void TryEveryEffect(long atMs, bool reduced)
        {
            pool.SetReducedMotion(reduced);
            pool.Advance(atMs);
            if (!reduced)
            {
                return;
            }

            foreach (EffectKind kind in Enum.GetValues(typeof(EffectKind)))
            {
                for (var location = 0; location < layout.LocationCount; location++)
                {
                    Assert.That(pool.TrySpawn(kind, location), Is.EqualTo(EffectSpawnResult.Reduced), "reduced motion spawns no " + kind + " effect at " + location);
                }
            }
        }

        /// <summary>Holds the window: every 125 ms step is compared structurally with the held state, every 250 ms step by pixel. Returns how many pixel comparisons ran.</summary>
        private IEnumerator HoldAndCompare(long fromMs, bool reduced, string signature, Color32[] pixels, int[] pixelComparisons)
        {
            for (var t = fromMs + StepMs; t <= fromMs + WindowMs; t += StepMs)
            {
                grid.AdvanceFrames(t, reduced);
                TryEveryEffect(t, reduced);
                yield return null;
                var now = WorldSignature();
                if (!string.Equals(signature, now, StringComparison.Ordinal))
                {
                    Assert.Fail("[" + profileId + "] something moved " + (t - fromMs) + " ms into the 10 s window under reduced motion: " + FirstDifference(signature, now));
                }

                if ((t - fromMs) % PixelEveryMs == 0)
                {
                    var moved = Changed(pixels, Capture());
                    pixelComparisons[0]++;
                    Assert.That(moved, Is.EqualTo(0), "[" + profileId + "] " + moved + " pixels changed " + (t - fromMs) + " ms into the 10 s window under reduced motion");
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- the cases

        [UnityTest]
        public IEnumerator NothingMovesOverTenSecondsWhenReducedMotionIsOnFromTheStart([Values(LookProfile.F006Id, LookProfile.PrototypeCId)] string id)
        {
            BuildWorld(id, true);
            yield return Settle(StartMs, true);
            var signature = WorldSignature();
            var pixels = Capture();
            Assert.That(Drawn(pixels), Is.GreaterThan(Width * Height / 10), "the world drew a substantial image, so a zero is not an empty frame");
            Assert.That(signature.Split('\n').Length, Is.GreaterThan(100), "the signature covers the machines, the site and the effect pool");
            AssertStateCues("at the start");
            var comparisons = new int[1];
            yield return HoldAndCompare(StartMs, true, signature, pixels, comparisons);
            Assert.That(comparisons[0], Is.EqualTo((int)(WindowMs / PixelEveryMs)), "every pixel comparison of the window ran");
            AssertStateCues("after 10 s");
            Assert.That(pool.ActiveCount + pool.DrainingCount, Is.Zero, "no effect plays under reduced motion");
        }

        [UnityTest]
        public IEnumerator SwitchingReducedMotionOnMidRunFreezesTheRunningMachinesAtTheirHeldPoseAndNothingMovesAfterwards([Values(LookProfile.F006Id, LookProfile.PrototypeCId)] string id)
        {
            BuildWorld(id, false);
            var motionSamples = new HashSet<string>();
            string stoppedSlot4 = null;
            string stoppedSlot6 = null;
            for (var t = StartMs; t <= StartMs + 3000; t += StepMs)
            {
                grid.AdvanceFrames(t, false);
                pool.Advance(t);
                yield return null;
                motionSamples.Add(SlotSignature(0));
                var s4 = SlotSignature(4);
                stoppedSlot4 = stoppedSlot4 ?? s4;
                Assert.That(s4, Is.EqualTo(stoppedSlot4), "the stopped machine of slot 4 holds still while its neighbours run");
                if (meshWorld)
                {
                    var s6 = SlotSignature(6);
                    stoppedSlot6 = stoppedSlot6 ?? s6;
                    Assert.That(s6, Is.EqualTo(stoppedSlot6), "the stopped machine of slot 6 holds still while its neighbours run");
                }
            }

            Assert.That(motionSamples.Count, Is.GreaterThan(3), "the running machine of slot 0 moved while motion was allowed (the detector sees motion)");
            Assert.That(pool.TrySpawn(EffectKind.Spark, 0), Is.EqualTo(EffectSpawnResult.Spawned), "an effect plays while motion is allowed");
            Assert.That(pool.ActiveCount, Is.GreaterThan(0));

            // Reduced motion goes on at 3 s: from the next frame everything is at its held pose, the effects are gone at once.
            var switchMs = StartMs + 3000 + StepMs;
            pool.SetReducedMotion(true);
            Assert.That(pool.ActiveCount + pool.DrainingCount, Is.Zero, "switching reduced motion on clears every effect at once");
            yield return Settle(switchMs, true);
            if (meshWorld)
            {
                for (var i = 0; i < states.Length; i++)
                {
                    var view = grid.MeshViewOf(i);
                    var spec = MeshMachineCatalog.For(keys[i]);
                    MeshMotion.Pose(spec.Motion, 0, true, true, out var carriage, out var spin);
                    Assert.That(view.CarriageS, Is.EqualTo(carriage).Within(1e-5f), "slot " + i + " (" + keys[i] + ") holds its rest carriage");
                    Assert.That(view.SpinDegrees, Is.EqualTo(spin).Within(1e-5f), "slot " + i + " holds its rest spin");
                }
            }

            var signature = WorldSignature();
            var pixels = Capture();
            Assert.That(Drawn(pixels), Is.GreaterThan(Width * Height / 10));
            AssertStateCues("right after the switch");
            var comparisons = new int[1];
            yield return HoldAndCompare(switchMs, true, signature, pixels, comparisons);
            Assert.That(comparisons[0], Is.EqualTo((int)(WindowMs / PixelEveryMs)));
            AssertStateCues("10 s after the switch");
        }

        [UnityTest]
        public IEnumerator TheControlRunWithMotionAllowedMovesTheRunningMachinesAndPixelsAndLeavesTheStoppedOnesStill([Values(LookProfile.F006Id, LookProfile.PrototypeCId)] string id)
        {
            BuildWorld(id, false);
            yield return Settle(StartMs, false);
            var pixels = Capture();
            var worldSignatures = new HashSet<string> { WorldSignature() };
            var runningSignatures = new HashSet<string>[states.Length];
            for (var i = 0; i < states.Length; i++)
            {
                runningSignatures[i] = new HashSet<string> { SlotSignature(i) };
            }

            var movedPixels = 0;
            for (var t = StartMs + StepMs; t <= StartMs + WindowMs; t += StepMs)
            {
                grid.AdvanceFrames(t, false);
                pool.Advance(t);
                yield return null;
                worldSignatures.Add(WorldSignature());
                for (var i = 0; i < states.Length; i++)
                {
                    runningSignatures[i].Add(SlotSignature(i));
                }

                if ((t - StartMs) % PixelEveryMs == 0)
                {
                    movedPixels = Math.Max(movedPixels, Changed(pixels, Capture()));
                }
            }

            // F007-C moves continuously (a new pose nearly every 125 ms step); the F006 sprites change only at the frame cadence of their loop, so it needs just more than one distinct state.
            Assert.That(worldSignatures.Count, Is.GreaterThan(meshWorld ? 10 : 1), "[" + profileId + "] the structural signature sees the motion of 10 s with motion allowed");
            Assert.That(movedPixels, Is.GreaterThan(0), "[" + profileId + "] the pixel comparison sees the motion of 10 s with motion allowed");
            for (var i = 0; i < states.Length; i++)
            {
                if (IsRunning(states[i]))
                {
                    Assert.That(runningSignatures[i].Count, Is.GreaterThan(1), "slot " + i + " (" + states[i] + ") moves when motion is allowed");
                }
                else if (IsStopped(states[i]))
                {
                    Assert.That(runningSignatures[i].Count, Is.EqualTo(1), "slot " + i + " (" + states[i] + ") is a stopped machine among running ones: it holds still even when motion is allowed");
                }
            }

            AssertStateCues("with motion allowed");
        }

        [UnityTest]
        public IEnumerator ReducedMotionRefusesEveryEffectAndTheStaticCuesOfARunningAndAStoppedMachineStayDifferent([Values(LookProfile.F006Id, LookProfile.PrototypeCId)] string id)
        {
            BuildWorld(id, false);
            yield return Settle(StartMs, false);
            var stopped = SlotSignature(4);
            Assert.That(pool.TrySpawn(EffectKind.BuildDust, 2), Is.EqualTo(EffectSpawnResult.Spawned), "motion allowed: an effect spawns");
            pool.SetReducedMotion(true);
            Assert.That(pool.ActiveCount, Is.Zero, "reduced motion clears it");
            Assert.That(pool.TrySpawn(EffectKind.BuildDust, 2), Is.EqualTo(EffectSpawnResult.Reduced), "and refuses a new one");
            grid.AdvanceFrames(StartMs + StepMs, true);
            yield return null;
            AssertStateCues("under reduced motion");
            Assert.That(SlotSignature(4), Is.EqualTo(stopped), "the stopped machine did not change at all");
        }
    }
}
#endif

using System;
using IdleFactory.Editor.Art;
using IdleFactory.Tests.EditMode.Fixtures;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T647 (F007; look-profile rules 3, 8 and 10; FR-016a, FR-020, FR-021): the layered machine view draws direction B from its four layers and direction A from one animated key.
    /// The expected positions come from the pipeline manifest (<c>originFromPivotPx</c>, <c>offsetInBaseCanvasPx</c>, the shared normalised pivot) and are stated independently of the
    /// view's own arithmetic. The frame clock is 8 fps at integer milliseconds; reduced motion pins frame 0.
    /// </summary>
    public sealed class LayeredMachineViewTests
    {
        private GameObject host;
        private Material additive;
        private Material multiply;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("layered-view-test") { hideFlags = HideFlags.HideAndDontSave };
            additive = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            multiply = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(additive);
            Object.DestroyImmediate(multiply);
        }

        private static LookProfile Profile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
            Assert.That(profile, Is.Not.Null, path);
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
            return profile;
        }

        private LayeredMachineView ConfiguredB(out PresentationSpriteCatalog catalog, out LayeredMachineLayout layout)
        {
            var profile = Profile(F007BArtIntegration.ProfilePath);
            catalog = profile.SpriteCatalog;
            layout = F007FirstMachineLayouts.LayoutForB();
            var view = host.AddComponent<LayeredMachineView>();
            Assert.That(view.Configure(catalog, layout, additive, multiply), Is.True, view.Problem);
            return view;
        }

        // ---------------------------------------------------------------------------------------------- layer alignment against the manifest

        [Test]
        public void TheBLayoutTakesTheOverlayOffsetAndTheShadowTintFromTheManifest()
        {
            var manifest = F007BArtIntegration.ReadManifest();
            var overlay = F007BArtIntegration.EntryOf(manifest, "overlay");
            var shadow = F007BArtIntegration.EntryOf(manifest, "shadow");
            var layout = F007FirstMachineLayouts.LayoutForB();
            Assert.That(layout.OverlayOffsetInBaseCanvasPx, Is.EqualTo(new Vector2Int(overlay.offsetInBaseCanvasPx[0], overlay.offsetInBaseCanvasPx[1])));
            Assert.That(layout.ShadowMultiplyTint, Is.EqualTo(new Color32((byte)shadow.multiplyTint[0], (byte)shadow.multiplyTint[1], (byte)shadow.multiplyTint[2], 255)));
            Assert.That(layout.ShadowStrengthCap, Is.EqualTo(shadow.shadowStrengthCap));
            Assert.That(layout.BaseKey, Is.EqualTo(F007BArtIntegration.BaseKey));
            Assert.That(layout.OverlayKey, Is.EqualTo(F007BArtIntegration.OverlayKey));
            Assert.That(layout.EmissiveKey, Is.EqualTo(F007BArtIntegration.EmissiveKey));
            Assert.That(layout.ShadowKey, Is.EqualTo(F007BArtIntegration.ShadowKey));
            Assert.That(layout.IsSingleKey, Is.False);
        }

        [Test]
        public void TheOverlayCanvasCentreSitsWhereTheManifestPutsTheMachineOriginInTheOverlay()
        {
            var view = ConfiguredB(out var catalog, out _);
            var manifest = F007BArtIntegration.ReadManifest();
            var overlayRow = F007BArtIntegration.EntryOf(manifest, "overlay");
            catalog.TryGetEntry(F007BArtIntegration.OverlayKey, out var overlayEntry);
            var frame = overlayEntry.GetFrame(0);

            // The manifest states the machine origin as a vector from the overlay pivot (x right, y down): so the overlay canvas centre is the negated vector from the origin.
            var originFromPivot = new Vector2(overlayRow.originFromPivotPx[0], overlayRow.originFromPivotPx[1]);
            var expectedCentre = new Vector2(-originFromPivot.x, originFromPivot.y) / overlayRow.ppu;
            var local = (Vector2)view.OverlayRenderer.transform.localPosition;
            var canvasCentre = local + (frame.rect.size * 0.5f - frame.pivot) / frame.pixelsPerUnit;
            Assert.That(canvasCentre.x, Is.EqualTo(expectedCentre.x).Within(1e-4f));
            Assert.That(canvasCentre.y, Is.EqualTo(expectedCentre.y).Within(1e-4f));
            Assert.That(frame.rect.size, Is.EqualTo(new Vector2(overlayRow.canvas[0], overlayRow.canvas[1])));
        }

        [Test]
        public void TheEmissiveAndShadowLayersCoverTheBaseCanvasRectangleAtHalfTheResolution()
        {
            var view = ConfiguredB(out var catalog, out _);
            catalog.TryGet(F007BArtIntegration.BaseKey, out var baseSprite);
            var baseOrigin = -baseSprite.pivot / baseSprite.pixelsPerUnit;
            var baseSize = baseSprite.rect.size / baseSprite.pixelsPerUnit;
            Assert.That(view.BaseRenderer.transform.localPosition, Is.EqualTo(Vector3.zero), "the base pivot is the machine origin");
            foreach (var layer in new[] { view.EmissiveRenderer, view.ShadowRenderer })
            {
                var sprite = layer.sprite;
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(baseSprite.pixelsPerUnit * 0.5f), "half resolution: half the pixels per unit");
                var size = sprite.rect.size / sprite.pixelsPerUnit;
                Assert.That(size.x, Is.EqualTo(baseSize.x).Within(1e-4f));
                Assert.That(size.y, Is.EqualTo(baseSize.y).Within(1e-4f));
                var origin = (Vector2)layer.transform.localPosition - sprite.pivot / sprite.pixelsPerUnit;
                Assert.That(origin.x, Is.EqualTo(baseOrigin.x).Within(1e-4f), layer.name + " left edge");
                Assert.That(origin.y, Is.EqualTo(baseOrigin.y).Within(1e-4f), layer.name + " bottom edge");
            }
        }

        [Test]
        public void EveryLayerSharesOnePivotTheMachineOrigin()
        {
            var view = ConfiguredB(out var catalog, out _);
            var manifest = F007BArtIntegration.ReadManifest();
            var baseRow = F007BArtIntegration.EntryOf(manifest, "base");
            catalog.TryGet(F007BArtIntegration.BaseKey, out var baseSprite);
            Assert.That(baseSprite.pivot.x / baseSprite.rect.width, Is.EqualTo(baseRow.pivot[0]).Within(1e-3f));
            Assert.That(baseSprite.pivot.y / baseSprite.rect.height, Is.EqualTo(baseRow.pivot[1]).Within(1e-3f));
            foreach (var layer in new[] { "emissive", "shadow" })
            {
                var row = F007BArtIntegration.EntryOf(manifest, layer);
                Assert.That(row.pivot[0], Is.EqualTo(baseRow.pivot[0]).Within(1e-5f), layer + " normalised pivot x equals the base");
                Assert.That(row.pivot[1], Is.EqualTo(baseRow.pivot[1]).Within(1e-5f), layer + " normalised pivot y equals the base");
            }

            Assert.That(view.transform.childCount, Is.EqualTo(4), "shadow, base, overlay and emissive");
        }

        [Test]
        public void TheLayersDrawInTheOrderShadowBodyOverlayEmissiveAndTheBlendMaterialsAreExplicit()
        {
            var view = ConfiguredB(out _, out _);
            view.SetSorting(0, 40);
            Assert.That(view.ShadowRenderer.sortingOrder, Is.EqualTo(40 + LayeredMachineView.ShadowOrderOffset));
            Assert.That(view.BaseRenderer.sortingOrder, Is.EqualTo(40 + LayeredMachineView.BaseOrderOffset));
            Assert.That(view.OverlayRenderer.sortingOrder, Is.EqualTo(40 + LayeredMachineView.OverlayOrderOffset));
            Assert.That(view.EmissiveRenderer.sortingOrder, Is.EqualTo(40 + LayeredMachineView.EmissiveOrderOffset));
            Assert.That(view.ShadowRenderer.sortingOrder, Is.LessThan(view.BaseRenderer.sortingOrder));
            Assert.That(view.EmissiveRenderer.sharedMaterial, Is.SameAs(additive));
            Assert.That(view.ShadowRenderer.sharedMaterial, Is.SameAs(multiply));
            Assert.That(view.ShadowRenderer.color, Is.EqualTo((Color)F007FirstMachineLayouts.LayoutForB().ShadowMultiplyTint));
        }

        [Test]
        public void ASingleKeyMachineDrawsOneRendererAtTheOriginAndAnimatesItsOwnKey()
        {
            var profile = Profile(F007AArtIntegration.ProfilePath);
            var view = host.AddComponent<LayeredMachineView>();
            Assert.That(view.Configure(profile.SpriteCatalog, F007FirstMachineLayouts.LayoutForA(), additive, multiply), Is.True, view.Problem);
            Assert.That(F007FirstMachineLayouts.LayoutForA().IsSingleKey, Is.True);
            Assert.That(view.transform.childCount, Is.EqualTo(1));
            Assert.That(view.BaseRenderer.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(view.BaseFrameCount, Is.EqualTo(F007AArtIntegration.RunFrames));
            Assert.That(view.OverlayFrameCount, Is.Zero);
            view.Advance(125, false);
            Assert.That(view.BaseFrame, Is.EqualTo(1), "8 fps: the second frame after 125 ms");
            profile.SpriteCatalog.TryGetEntry(F007AArtIntegration.MinerKey, out var entry);
            Assert.That(view.BaseRenderer.sprite, Is.SameAs(entry.GetFrame(1)));
        }

        // ---------------------------------------------------------------------------------------------- the clock

        [TestCase(0L, 0)]
        [TestCase(124L, 0)]
        [TestCase(125L, 1)]
        [TestCase(249L, 1)]
        [TestCase(250L, 2)]
        [TestCase(1624L, 12)]
        [TestCase(1749L, 13)]
        [TestCase(1750L, 0)]
        [TestCase(3500L, 0)]
        [TestCase(3625L, 1)]
        public void TheFrameIsFloorTimeTimesEightPerSecondModuloFourteen(long milliseconds, int expected)
        {
            Assert.That(LayeredMachineView.FrameAt(milliseconds, 8f, 14, false), Is.EqualTo(expected));
        }

        [Test]
        public void AStillEntryReducedMotionAndABadRateAllShowFrameZero()
        {
            Assert.That(LayeredMachineView.FrameAt(5000, 8f, 1, false), Is.Zero, "a still entry");
            Assert.That(LayeredMachineView.FrameAt(5000, 0f, 14, false), Is.Zero, "no rate");
            Assert.That(LayeredMachineView.FrameAt(-1, 8f, 14, false), Is.Zero, "no negative time");
            for (var ms = 0L; ms < 4000; ms += 37)
            {
                Assert.That(LayeredMachineView.FrameAt(ms, 8f, 14, true), Is.Zero, "reduced motion at " + ms);
            }
        }

        [Test]
        public void TheOverlayFollowsTheManifestRateAndReducedMotionPinsFrameZero()
        {
            var view = ConfiguredB(out var catalog, out _);
            var manifest = F007BArtIntegration.ReadManifest();
            var overlayRow = F007BArtIntegration.EntryOf(manifest, "overlay");
            catalog.TryGetEntry(F007BArtIntegration.OverlayKey, out var entry);
            Assert.That(entry.FramesPerSecond, Is.EqualTo((float)overlayRow.fps), "the rate is the manifest's");
            Assert.That(view.OverlayFrameCount, Is.EqualTo(overlayRow.frames));

            view.Advance(625, false);
            Assert.That(view.OverlayFrame, Is.EqualTo(5), "625 ms at 8 fps");
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(entry.GetFrame(5)));
            Assert.That(view.BaseFrame, Is.Zero, "the base of B is a still");

            view.Advance(625, true);
            Assert.That(view.OverlayFrame, Is.Zero, "reduced motion: frame 0, no decorative motion");
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(entry.GetFrame(0)));
            view.Advance(1750, true);
            Assert.That(view.OverlayFrame, Is.Zero);
        }

        // ---------------------------------------------------------------------------------------------- allocations (rule 10)

        [Test]
        public void TheSteadyPathAllocatesNothingForBAndForA()
        {
            var b = ConfiguredB(out _, out _);
            var profileA = Profile(F007AArtIntegration.ProfilePath);
            var hostA = new GameObject("layered-view-a") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var a = hostA.AddComponent<LayeredMachineView>();
                Assert.That(a.Configure(profileA.SpriteCatalog, F007FirstMachineLayouts.LayoutForA(), additive, multiply), Is.True, a.Problem);

                // Positive control: the counter sees an allocation, so a zero below is a measurement and not a blind recorder (it returns 0 for GetAllocatedBytes in the editor).
                Assert.That(GcAllocationCounter.Count(() => GC.KeepAlive(new object[64])), Is.GreaterThan(0), "the GC.Alloc recorder is live");

                for (var warm = 0L; warm < 4000; warm += 16)
                {
                    b.Advance(warm, false);
                    a.Advance(warm, false);
                }

                var allocations = GcAllocationCounter.Count(() =>
                {
                    for (var ms = 4000L; ms < 40000L; ms += 16)
                    {
                        b.Advance(ms, false);
                        a.Advance(ms, false);
                        b.Advance(ms, true);
                        a.Advance(ms, true);
                    }
                });
                Assert.That(allocations, Is.Zero, "0 allocations per frame on the steady path of both machines, running and reduced");
            }
            finally
            {
                Object.DestroyImmediate(hostA);
            }
        }

        // ---------------------------------------------------------------------------------------------- fail closed

        [Test]
        public void AKeyThatTheCatalogLacksFailsClosedAndDrawsNothing()
        {
            var profile = Profile(F007BArtIntegration.ProfilePath);
            var view = host.AddComponent<LayeredMachineView>();
            var broken = new LayeredMachineLayout("miner", F007BArtIntegration.BaseKey, "F007-B-NO-SUCH-OVERLAY", string.Empty, string.Empty, Vector2Int.zero, new Color32(255, 255, 255, 255), 1f);
            Assert.That(view.Configure(profile.SpriteCatalog, broken, additive, multiply), Is.False);
            Assert.That(view.Problem, Is.EqualTo("presentation.key.unresolved: F007-B-NO-SUCH-OVERLAY"));
            Assert.That(view.IsConfigured, Is.False);
            Assert.That(view.BaseRenderer == null || !view.BaseRenderer.enabled, Is.True, "nothing is drawn");
            view.Advance(500, false);
            Assert.That(view.BaseFrame, Is.EqualTo(-1), "an unconfigured view does not advance");
        }

        [Test]
        public void AnEmissiveOrShadowLayerWithoutItsBlendMaterialIsRejected()
        {
            var profile = Profile(F007BArtIntegration.ProfilePath);
            var view = host.AddComponent<LayeredMachineView>();
            Assert.That(view.Configure(profile.SpriteCatalog, F007FirstMachineLayouts.LayoutForB(), null, multiply), Is.False);
            Assert.That(view.Problem, Does.Contain("blend materials"));
        }

        [Test]
        public void TheOverlayPlacementMathMatchesAHandCalculatedCase()
        {
            // A 448 x 300 base with its pivot at (230, 156) from the bottom left (144 from the top), a 195 x 178 overlay at offset (60, 41): centre (157.5, 130) from the top left.
            var centre = LayeredMachineLayout.OverlayCentreFromOrigin(new Vector2(448, 300), new Vector2(230, 156), 128f, new Vector2Int(60, 41), new Vector2(195, 178));
            Assert.That(centre.x, Is.EqualTo(-72.5f / 128f).Within(1e-6f));
            Assert.That(centre.y, Is.EqualTo(14f / 128f).Within(1e-6f), "14 px above the origin");
            Assert.That(LayeredMachineLayout.PositionForCentre(centre, new Vector2(97.5f, 89f), new Vector2(195, 178), 128f), Is.EqualTo(centre), "a centre pivot sits at the centre");
        }
    }
}

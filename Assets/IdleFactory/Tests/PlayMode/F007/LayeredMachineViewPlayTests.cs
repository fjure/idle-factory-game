using System.Collections;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T647 (F007; look-profile rule 10): the layered machine view in Play Mode with flat-colour stand-in sprites (no asset database, so the same test can run in a player): a strip overlay
    /// that steps at 8 fps with the presentation clock, a still base, an additive emissive and a multiplied shadow on explicit materials, reduced motion on frame 0, and a layout whose key the
    /// catalog lacks drawing nothing. The real B and A assets are checked in Edit Mode (<c>LayeredMachineViewTests</c>) against the manifest; the allocation count is measured there too,
    /// because the GC recorder is an editor facility.
    /// </summary>
    public sealed class LayeredMachineViewPlayTests
    {
        private readonly List<Object> owned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in owned)
            {
                if (item != null)
                {
                    Object.Destroy(item);
                }
            }

            owned.Clear();
        }

        private Sprite Solid(int width, int height, Vector2 pivot, float ppu, Color32 colour)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = colour;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, ppu, 0, SpriteMeshType.FullRect);
            owned.Add(texture);
            owned.Add(sprite);
            return sprite;
        }

        private PresentationSpriteCatalog Catalog(out Sprite[] frames)
        {
            var baseSprite = Solid(64, 48, new Vector2(0.5f, 0.5f), 32f, new Color32(80, 90, 110, 255));
            frames = new[]
            {
                Solid(16, 16, new Vector2(0.5f, 0.5f), 32f, new Color32(200, 40, 40, 255)),
                Solid(16, 16, new Vector2(0.5f, 0.5f), 32f, new Color32(40, 200, 40, 255)),
                Solid(16, 16, new Vector2(0.5f, 0.5f), 32f, new Color32(40, 40, 200, 255)),
            };
            var emissive = Solid(32, 24, new Vector2(0.5f, 0.5f), 16f, new Color32(255, 220, 120, 255));
            var shadow = Solid(32, 24, new Vector2(0.5f, 0.5f), 16f, new Color32(60, 80, 120, 80));
            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(new[]
            {
                new PresentationSpriteEntry("T-BASE", baseSprite),
                new PresentationSpriteEntry("T-OVERLAY", frames, 8f),
                new PresentationSpriteEntry("T-EMISSIVE", emissive),
                new PresentationSpriteEntry("T-SHADOW", shadow),
            });
            Assert.That(catalog.IsValid, Is.True, catalog.Error);
            return catalog;
        }

        private Material Blend()
        {
            var material = new Material(Shader.Find("Sprites/Default"));
            owned.Add(material);
            return material;
        }

        private LayeredMachineView NewView()
        {
            var host = new GameObject("layered-view");
            owned.Add(host);
            return host.AddComponent<LayeredMachineView>();
        }

        private static LayeredMachineLayout Layout(string overlay = "T-OVERLAY") =>
            new LayeredMachineLayout("miner", "T-BASE", overlay, "T-EMISSIVE", "T-SHADOW", new Vector2Int(24, 16), new Color32(60, 80, 120, 255), 0.3f);

        [UnityTest]
        public IEnumerator TheOverlayStepsAtEightFramesPerSecondAndReducedMotionHoldsFrameZero()
        {
            var catalog = Catalog(out var frames);
            var view = NewView();
            Assert.That(view.Configure(catalog, Layout(), Blend(), Blend()), Is.True, view.Problem);
            yield return null;

            Assert.That(view.BaseRenderer.enabled && view.OverlayRenderer.enabled && view.EmissiveRenderer.enabled && view.ShadowRenderer.enabled, Is.True);
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[0]), "frame 0 right after configuration");

            view.Advance(125, false);
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[1]));
            view.Advance(250, false);
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[2]));
            view.Advance(375, false);
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[0]), "it loops over three frames");

            view.Advance(250, true);
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[0]), "reduced motion: frame 0");
            Assert.That(view.OverlayFrame, Is.Zero);
            Assert.That(view.BaseFrame, Is.Zero);
            yield return null;
            Assert.That(view.OverlayRenderer.sprite, Is.SameAs(frames[0]));
        }

        [UnityTest]
        public IEnumerator AMissingKeyDrawsNothingAndAReconfigurationRecoversTheLayers()
        {
            var catalog = Catalog(out _);
            var view = NewView();
            Assert.That(view.Configure(catalog, Layout("T-NOPE"), Blend(), Blend()), Is.False);
            Assert.That(view.Problem, Does.StartWith(LayeredMachineView.KeyUnresolvedCode));
            yield return null;
            Assert.That(view.transform.childCount == 0 || !view.BaseRenderer.enabled, Is.True);

            Assert.That(view.Configure(catalog, Layout(), Blend(), Blend()), Is.True, view.Problem);
            Assert.That(view.Problem, Is.Empty);
            Assert.That(view.BaseRenderer.enabled, Is.True);
            Assert.That(view.transform.childCount, Is.EqualTo(4), "the renderers are reused, not duplicated");
            Assert.That(view.Configure(catalog, Layout(), Blend(), Blend()), Is.True);
            Assert.That(view.transform.childCount, Is.EqualTo(4));
        }

        [Test]
        public void TheLayersAreVisibleThroughTheirRendererBounds()
        {
            var catalog = Catalog(out _);
            var view = NewView();
            Assert.That(view.Configure(catalog, Layout(), Blend(), Blend()), Is.True, view.Problem);
            var bounds = view.WorldBounds;
            Assert.That(bounds.size.x, Is.GreaterThanOrEqualTo(64f / 32f - 1e-3f), "at least the base width in world units");
            Assert.That(bounds.size.y, Is.GreaterThanOrEqualTo(48f / 32f - 1e-3f));
        }
    }
}

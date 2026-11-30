#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>The two ways of mixing real-time meshes with the world sprites that the C1 spike decides between (ARCH-3).</summary>
    public enum C1Route
    {
        /// <summary>Route (a): sprites are placed at a depth (floor far, overlays near) and the meshes are opaque, written to and tested against the depth buffer.</summary>
        DepthPlacedSprites = 0,

        /// <summary>Route (b): the meshes sit in the transparent queue (still opaque, ZWrite on) and take their place among the sprites through sorting layer and sorting order.</summary>
        TransparentQueueMeshes = 1,
    }

    /// <summary>
    /// T625 (C1 feasibility spike, research R06 amendment ARCH-3, Direction C brief section 8): the order test of the Universal Renderer path, rendered for real.
    /// Every test switches <see cref="QualitySettings.renderPipeline"/> to the dev-only <c>F007C_UniversalURP.asset</c> (as <c>DevRenderPipelineSwitch</c> does in a dev player),
    /// draws flat-coloured stand-ins for every layer of the required order into a RenderTexture and reads pixels where exactly two layers overlap. The required order,
    /// bottom to top, is floor, contact-shadow blob, meshes by row, attention marker, effect, selection frame, state indicator. Each route is tested on the same table, and
    /// every probe has a negative control that proves the pixel can show the wrong layer. The sort numbers below mirror <c>IdleFactory.DevTools.C1SortTable</c>; the
    /// DevTools test assembly cannot be referenced from here; <c>C1SpikeDevToolsTests.TheSortTableMatchesTheCopyInC1SortingTests</c> (which can reference both) compares the two against these constants, so they are public.
    /// </summary>
    public sealed class C1SortingTests
    {
        // ---- the order table (copy of IdleFactory.DevTools.C1SortTable) ----
        public const string FloorBaseLayer = "WorldBase";
        public const string MeshLayer = "Default";
        public const string OverlayLayer = "Overlay";
        public const int FloorOrder = 0;
        public const int BlobOrder = -100;
        public const int MeshOrderBase = 0;
        public const int MarkerOrderBase = 1000;
        public const int EffectOrderBase = 2000;
        public const int FrameOrderBase = 3000;
        public const int IndicatorOrderBase = 4000;
        public const int RowStride = 8;

        public static int MeshOrder(int sortKey) => MeshOrderBase + sortKey * RowStride;

        public static int InterleaveOrder(int sortKey) => MeshOrder(sortKey) + RowStride / 2;

        internal const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        internal const string ToonMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007CSpikeToon.mat";
        internal const string LitSpriteMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007CSpikeLitSprite.mat";
        private const string DeckSpritePath = "Assets/IdleFactory/Art/F006/ground/f006-ground-deck_00.png";
        private const float ElevationDegrees = 30f;
        private const int Size = 512;
        private const float Scale = 20f;

        private enum Element { Floor, Blob, Mesh, Marker, Effect, Frame, Indicator }

        private static readonly Element[] BottomToTop = { Element.Floor, Element.Blob, Element.Mesh, Element.Marker, Element.Effect, Element.Frame, Element.Indicator };

        private static readonly Dictionary<Element, Color32> Colours = new Dictionary<Element, Color32>
        {
            { Element.Floor, new Color32(0, 150, 0, 255) },
            { Element.Blob, new Color32(0, 0, 200, 255) },
            { Element.Mesh, new Color32(200, 0, 0, 255) },
            { Element.Marker, new Color32(255, 255, 0, 255) },
            { Element.Effect, new Color32(255, 0, 255, 255) },
            { Element.Frame, new Color32(0, 255, 255, 255) },
            { Element.Indicator, new Color32(255, 255, 255, 255) },
        };

        private RenderPipelineAsset previousPipeline;
        private AmbientMode previousAmbientMode;
        private RenderPipelineAsset devPipeline;
        private readonly List<Object> created = new List<Object>();
        private RenderTexture target;
        private Camera camera;
        private Sprite whiteSprite;
        private Material spriteMaterial;
        private Material meshMaterialOpaque;
        private Material meshMaterialTransparentQueue;

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // setup
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            devPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            Assert.That(devPipeline, Is.Not.Null, PipelinePath + " exists (create it with F007CSpikeAssets.CreateAssets)");
            previousPipeline = QualitySettings.renderPipeline;
            previousAmbientMode = RenderSettings.ambientMode;
            QualitySettings.renderPipeline = devPipeline;
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(devPipeline), "the dev pipeline is assigned through QualitySettings.renderPipeline");
            yield return null;
            yield return null;

        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (camera != null)
            {
                camera.targetTexture = null;
            }

            if (target != null)
            {
                target.Release();
                Object.DestroyImmediate(target);
            }

            foreach (var item in created)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            created.Clear();
            RenderSettings.ambientMode = previousAmbientMode;
            QualitySettings.renderPipeline = previousPipeline;
            yield return null;
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(previousPipeline), "the shipped pipeline is current again after a dev run");
            Assert.That(AssetDatabase.GetAssetPath(QualitySettings.renderPipeline), Is.EqualTo("Assets/IdleFactory/Rendering/IdleFactoryURP.asset"));
        }

        private T Track<T>(T item) where T : Object
        {
            created.Add(item);
            return item;
        }

        private void BuildKit(C1Route route, float cameraZOverride = float.NaN)
        {
            var texture = Track(new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point });
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            whiteSprite = Track(Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f));

            spriteMaterial = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")));
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Assert.That(unlit, Is.Not.Null, "URP Unlit shader");
            meshMaterialOpaque = Track(new Material(unlit));
            meshMaterialTransparentQueue = Track(new Material(unlit) { renderQueue = (int)RenderQueue.Transparent });
            meshMaterialTransparentQueue.SetFloat("_ZWrite", 1f);

            target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Point };
            target.Create();
            var cameraObject = Track(new GameObject("C1 test camera"));
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Size / (2f * Scale);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 80f;
            camera.targetTexture = target;
            var z = float.IsNaN(cameraZOverride) ? (route == C1Route.DepthPlacedSprites ? -30f : -10f) : cameraZOverride;
            cameraObject.transform.position = new Vector3(0f, 0f, z);
        }

        private static Quaternion GroundRotation() =>
            Quaternion.AngleAxis(-ElevationDegrees, Vector3.right) * Quaternion.AngleAxis(45f, Vector3.up);

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // element factories
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        private float SpriteZ(C1Route route, Element element, bool shippedZeroConvention)
        {
            if (route == C1Route.TransparentQueueMeshes || shippedZeroConvention)
            {
                return 0f;
            }

            switch (element)
            {
                case Element.Floor: return 20f;
                case Element.Blob: return 19.5f;
                default: return -20f;
            }
        }

        private static void OrderFor(Element element, int sortKey, out string layer, out int order)
        {
            switch (element)
            {
                case Element.Floor: layer = FloorBaseLayer; order = FloorOrder; break;
                case Element.Blob: layer = MeshLayer; order = BlobOrder; break;
                case Element.Mesh: layer = MeshLayer; order = MeshOrder(sortKey); break;
                case Element.Marker: layer = OverlayLayer; order = MarkerOrderBase + sortKey * RowStride; break;
                case Element.Effect: layer = OverlayLayer; order = EffectOrderBase + sortKey * RowStride; break;
                case Element.Frame: layer = OverlayLayer; order = FrameOrderBase + sortKey * RowStride; break;
                default: layer = OverlayLayer; order = IndicatorOrderBase + sortKey * RowStride; break;
            }
        }

        private GameObject AddElement(C1Route route, Element element, Vector2 centre, float size, int sortKey, Color32? colourOverride = null, bool shippedZeroConvention = false, float meshZ = 4f)
        {
            var colour = colourOverride ?? Colours[element];
            OrderFor(element, sortKey, out var layer, out var order);
            if (element == Element.Mesh)
            {
                var cube = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.position = new Vector3(centre.x, centre.y, meshZ);
                cube.transform.rotation = GroundRotation();
                cube.transform.localScale = Vector3.one * size;
                var renderer = cube.GetComponent<MeshRenderer>();
                var material = Track(new Material(route == C1Route.DepthPlacedSprites ? meshMaterialOpaque : meshMaterialTransparentQueue));
                material.SetColor("_BaseColor", colour);
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = layer;
                renderer.sortingOrder = order;
                return cube;
            }

            var sprite = Track(new GameObject(element.ToString()));
            sprite.transform.position = new Vector3(centre.x, centre.y, SpriteZ(route, element, shippedZeroConvention));
            sprite.transform.localScale = new Vector3(size, size, 1f);
            var spriteRenderer = sprite.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = whiteSprite;
            spriteRenderer.sharedMaterial = spriteMaterial;
            spriteRenderer.color = colour;
            spriteRenderer.sortingLayerName = layer;
            spriteRenderer.sortingOrder = order;
            return sprite;
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // rendering and probing
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        private Func<Vector2, Color32> lastProbe;

        private IEnumerator Render()
        {
            // Two frames: the first creates the camera's renderer state and any lazily compiled variant, the second is the one that is read.
            yield return null;
            yield return null;
            // No WaitForEndOfFrame: it never resumes in the batch-mode Play Mode runner. The camera renders into the RenderTexture during the frame loop, so the previous frame is complete here.
            yield return null;
            var previousActive = RenderTexture.active;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            created.Add(read);
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = previousActive;
            var cameraPosition = camera.transform.position;
            lastProbe = world =>
            {
                var x = Mathf.Clamp(Mathf.RoundToInt((world.x - cameraPosition.x) * Scale + Size * 0.5f), 0, Size - 1);
                var y = Mathf.Clamp(Mathf.RoundToInt((world.y - cameraPosition.y) * Scale + Size * 0.5f), 0, Size - 1);
                return read.GetPixel(x, y);
            };
        }

        private static string Describe(Color32 colour) => string.Format(CultureInfo.InvariantCulture, "({0},{1},{2})", colour.r, colour.g, colour.b);

        private static void AssertColour(Color32 actual, Color32 expected, string what)
        {
            Assert.That(Mathf.Abs(actual.r - expected.r), Is.LessThanOrEqualTo(10), what + ": got " + Describe(actual) + ", expected " + Describe(expected));
            Assert.That(Mathf.Abs(actual.g - expected.g), Is.LessThanOrEqualTo(10), what + ": got " + Describe(actual) + ", expected " + Describe(expected));
            Assert.That(Mathf.Abs(actual.b - expected.b), Is.LessThanOrEqualTo(10), what + ": got " + Describe(actual) + ", expected " + Describe(expected));
        }

        private static bool IsColour(Color32 actual, Color32 expected) =>
            Mathf.Abs(actual.r - expected.r) <= 10 && Mathf.Abs(actual.g - expected.g) <= 10 && Mathf.Abs(actual.b - expected.b) <= 10;

        private static Vector2 CellCentre(int index) => new Vector2((index % 5 - 2) * 5f, (index / 5 - 2) * 5f);

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 1. pairwise order: every lower layer against every higher layer
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnityTest]
        public IEnumerator EveryLayerDrawsOverEveryLowerLayerInTheRequiredOrder([Values(C1Route.DepthPlacedSprites, C1Route.TransparentQueueMeshes)] C1Route route)
        {
            BuildKit(route);
            var pairs = new List<(Element lower, Element upper, Vector2 centre)>();
            var cell = 0;
            for (var i = 0; i < BottomToTop.Length; i++)
            {
                for (var j = i + 1; j < BottomToTop.Length; j++)
                {
                    var centre = CellCentre(cell++);
                    pairs.Add((BottomToTop[i], BottomToTop[j], centre));
                    AddElement(route, BottomToTop[i], centre, BottomToTop[i] == Element.Mesh ? 3.0f : 4.4f, 1);
                    AddElement(route, BottomToTop[j], centre, BottomToTop[j] == Element.Mesh ? 1.4f : 2.0f, 1);
                }
            }

            Assert.That(pairs.Count, Is.EqualTo(21));
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;

            foreach (var (lower, upper, centre) in pairs)
            {
                AssertColour(probe(centre), Colours[upper], route + ": " + upper + " over " + lower + " at the overlap");
                AssertColour(probe(centre + new Vector2(1.5f, 0f)), Colours[lower], route + ": " + lower + " stays visible beside " + upper);
            }
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 2. negative controls: the probe can show the wrong layer
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnityTest]
        public IEnumerator Control_RouteB_AMeshWithALowerSortingOrderThanTheFloorIsHiddenByIt()
        {
            BuildKit(C1Route.TransparentQueueMeshes);
            var centre = CellCentre(12);
            AddElement(C1Route.TransparentQueueMeshes, Element.Floor, centre, 4.4f, 1);
            var mesh = AddElement(C1Route.TransparentQueueMeshes, Element.Mesh, centre, 3.0f, 1);
            // Reverse the order on purpose: the mesh moves to a layer below the floor.
            var renderer = mesh.GetComponent<MeshRenderer>();
            renderer.sortingLayerName = "WorldBase";
            renderer.sortingOrder = -50;
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            AssertColour(probe(centre), Colours[Element.Floor], "a mesh sorted below the floor is covered by the floor");
        }

        [UnityTest]
        public IEnumerator Control_RouteA_SpritesAtTheShippedZeroDepthHideTheMeshBehindTheFloor()
        {
            // The finding behind the decision: the shipped views write z = 0 for every sprite. With opaque meshes at z > 0 (behind the sprite plane) the floor, which is a sprite at z = 0,
            // is nearer than the mesh and passes the depth test over it, so route (a) cannot work without per-view depth changes.
            const C1Route route = C1Route.DepthPlacedSprites;
            BuildKit(route, -10f);
            var centre = CellCentre(12);
            AddElement(route, Element.Floor, centre, 4.4f, 1, shippedZeroConvention: true);
            AddElement(route, Element.Mesh, centre, 3.0f, 1, meshZ: 4f);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            AssertColour(probe(centre), Colours[Element.Floor], "route (a) with the shipped z = 0: the floor covers the mesh (the negative result that rules the convention out)");
        }

        [UnityTest]
        public IEnumerator Control_RouteB_AMeshNearerThanTheSpritePlaneHidesTheOverlayThatSortsAboveIt()
        {
            // The other half of the route (b) rule: the mesh depth range must lie behind the sprite plane. A mesh at z < 0 writes depth in front of the z = 0 overlay sprites,
            // which then fail their own depth test although they sort above it.
            const C1Route route = C1Route.TransparentQueueMeshes;
            BuildKit(route);
            var centre = CellCentre(12);
            AddElement(route, Element.Mesh, centre, 3.0f, 1, meshZ: -3f);
            AddElement(route, Element.Indicator, centre, 2.0f, 1);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            Assert.That(IsColour(probe(centre), Colours[Element.Indicator]), Is.False, "an indicator at z = 0 behind a mesh at z = -3 is depth-rejected (the pixel is the mesh, " + Describe(probe(centre)) + ")");
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 3. overhang with the real lattice: a tall front mesh over its back neighbour
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        /// <summary>A pixel, relative to the front plate, where the front mesh's depth is farther than the back mesh's when both meshes have the same root depth (found with a ray cast of the two boxes: 241 of 2,928 overlap samples; the interior pixel with the widest margin, 1.3 depth units).</summary>
        private static readonly Vector2 DepthProbeOffset = new Vector2(0f, 4.55f);

        private sealed class OverhangScene
        {
            public Vector2 BackPlate;
            public Vector2 FrontPlate;
            public Vector2 BackIndicator;
            public Vector2 BackFrame;
            public Vector2 BackMarker;
            public Vector2 BackEffect;
            public Vector2 BackBlob;
            public Vector2 OverlapProbe;
        }

        private OverhangScene BuildOverhang(C1Route route, bool withBackOverlays, bool rowConsistentDepth = true)
        {
            // Two vertical neighbours of the shipped portrait lattice, column 0: location 3 (sort key 1) behind location 6 (sort key 2).
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var back = new BuildingLocationId(3);
            var front = new BuildingLocationId(6);
            Assert.That(layout.SortKeyOf(front), Is.GreaterThan(layout.SortKeyOf(back)), "the front location has the larger sort key");
            var origin = (layout.PlateCentreOf(back) + layout.PlateCentreOf(front)) * 0.5f;
            var scene = new OverhangScene
            {
                BackPlate = layout.PlateCentreOf(back) - origin,
                FrontPlate = layout.PlateCentreOf(front) - origin,
            };
            var backRect = layout.MachineRectOf(back);
            scene.BackIndicator = new Vector2(scene.BackPlate.x, backRect.yMax - 0.5f - origin.y);
            scene.BackFrame = scene.BackPlate;
            scene.BackMarker = new Vector2(scene.BackPlate.x + 0.2f, scene.BackPlate.y + 0.3f);
            scene.BackEffect = new Vector2(scene.BackPlate.x - 0.2f, scene.BackPlate.y + 0.2f);
            scene.BackBlob = scene.BackPlate;
            scene.OverlapProbe = scene.BackPlate;

            var backKey = layout.SortKeyOf(back);
            var frontKey = layout.SortKeyOf(front);
            var pitchDepth = SlotGridLayout.PitchY / Mathf.Tan(ElevationDegrees * Mathf.Deg2Rad);
            // Row-consistent depth: the back row is farther along the camera axis by one pitch times cot(elevation).
            var backZ = rowConsistentDepth ? 4f + (frontKey - backKey) * pitchDepth : 4f;
            var frontZ = 4f;
            AddElement(route, Element.Floor, Vector2.zero, 14f, 0);
            AddElement(route, Element.Blob, scene.BackBlob, 3.0f, backKey);
            // Tall meshes that rise from their plates (the cube is stretched to 5 units, its centre lifted 2 units): the front one overhangs the whole back location.
            var backMesh = AddElement(route, Element.Mesh, scene.BackPlate, 1.7f, backKey, new Color32(200, 0, 0, 255), meshZ: backZ).transform;
            backMesh.localScale = new Vector3(1.9f, 5.0f, 1.9f);
            backMesh.position = new Vector3(scene.BackPlate.x, scene.BackPlate.y + 2.0f, backZ);
            var frontMesh = AddElement(route, Element.Mesh, scene.FrontPlate, 1.7f, frontKey, new Color32(220, 120, 0, 255), meshZ: frontZ).transform;
            frontMesh.localScale = new Vector3(1.9f, 5.0f, 1.9f);
            frontMesh.position = new Vector3(scene.FrontPlate.x, scene.FrontPlate.y + 2.0f, frontZ);
            if (withBackOverlays)
            {
                AddElement(route, Element.Marker, scene.BackMarker, 0.8f, backKey);
                AddElement(route, Element.Effect, scene.BackEffect, 0.8f, backKey);
                AddElement(route, Element.Frame, scene.BackFrame, 0.6f, backKey);
                AddElement(route, Element.Indicator, scene.BackIndicator, 0.9f, backKey);
            }

            return scene;
        }

        [UnityTest]
        public IEnumerator TheFrontMeshCoversTheBackNeighboursBlobAndOverlapsItsBodyByRow([Values(C1Route.DepthPlacedSprites, C1Route.TransparentQueueMeshes)] C1Route route)
        {
            BuildKit(route);
            var scene = BuildOverhang(route, withBackOverlays: false);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            // The front mesh is tall (the cube is stretched to 4 units): it overhangs the back location, so at the back plate centre the pixel is the FRONT mesh, never the back mesh or its blob.
            AssertColour(probe(scene.OverlapProbe), new Color32(220, 120, 0, 255), route + ": the front mesh draws over the back mesh and the back blob");
            // Mesh against mesh is decided by the depth buffer (ZWrite on), so this pixel, where the front mesh's top lies over the back mesh's body, is front-coloured only with row-consistent depth.
            AssertColour(probe(scene.FrontPlate + DepthProbeOffset), new Color32(220, 120, 0, 255), route + ": the front mesh wins the overlap pixel that the equal-depth control loses");
            // Where only the back mesh shows (above the front mesh's top) the back mesh is visible.
            AssertColour(probe(scene.BackPlate + new Vector2(0f, 3.4f)), new Color32(200, 0, 0, 255), route + ": the back mesh is visible above the front mesh's top");
        }

        [UnityTest]
        public IEnumerator TheBackNeighboursIndicatorFrameMarkerAndEffectStayVisibleOverTheFrontMeshOverhang([Values(C1Route.DepthPlacedSprites, C1Route.TransparentQueueMeshes)] C1Route route)
        {
            BuildKit(route);
            var scene = BuildOverhang(route, withBackOverlays: true);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            // The indicator and the frame of the back location lie inside the area that the front mesh covers; the brief demands that no mesh ever hides them.
            AssertColour(probe(scene.BackIndicator), Colours[Element.Indicator], route + ": the back indicator is over the front mesh");
            AssertColour(probe(scene.BackFrame), Colours[Element.Frame], route + ": the back selection frame is over the front mesh, effect and marker");
            // Order among the overlays of one location: effect over marker where they overlap, frame over effect.
            AssertColour(probe(scene.BackPlate + new Vector2(0.5f, 0.5f)), Colours[Element.Marker], route + ": the marker shows where nothing sits over it, over the front mesh");
            AssertColour(probe(scene.BackPlate + new Vector2(0.1f, 0.5f)), Colours[Element.Effect], route + ": the effect is over the marker");
        }

        [UnityTest]
        public IEnumerator Control_TheOverhangPixelIsReallyCoveredByTheFrontMeshWhenNoOverlayIsDrawn([Values(C1Route.DepthPlacedSprites, C1Route.TransparentQueueMeshes)] C1Route route)
        {
            BuildKit(route);
            var scene = BuildOverhang(route, withBackOverlays: false);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            AssertColour(probe(scene.BackIndicator), new Color32(220, 120, 0, 255), route + ": without the indicator the pixel belongs to the front mesh (the overlay test is not vacuous)");
        }

        [UnityTest]
        public IEnumerator Control_RouteB_MeshAgainstMeshIsDecidedByTheDepthBufferSoEqualRootDepthRejectsTheFrontMesh()
        {
            // The front mesh draws after the back mesh (higher sorting order) but with both roots at the same depth its upper part lies behind the back mesh's body at this pixel, and ZWrite on
            // rejects it: sorting order alone does not decide mesh against mesh in route (b). Row-consistent root depth is the load-bearing rule (the same pixel is front-coloured in the tests above).
            const C1Route route = C1Route.TransparentQueueMeshes;
            BuildKit(route);
            var scene = BuildOverhang(route, withBackOverlays: false, rowConsistentDepth: false);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            AssertColour(probe(scene.FrontPlate + DepthProbeOffset), new Color32(200, 0, 0, 255), "equal root depth: the back mesh shows where the front mesh is depth-rejected");
            AssertColour(probe(scene.OverlapProbe), new Color32(220, 120, 0, 255), "equal root depth still lets the front mesh win elsewhere (the control rejects only part of the overlap)");
        }

        [UnityTest]
        public IEnumerator ATwoDSpriteInterleavesBetweenTwoMeshesBecauseSpritesDoNotWriteDepth()
        {
            // A tall 2D element (a slice of the stage-3 gantry, for example) has to sit over the back machine and under the front one. Route (b) has free orders between two rows
            // (InterleaveOrder). It works only because a sprite writes no depth: drawn after the back mesh it passes the depth test against it (the mesh lies behind the sprite plane) and
            // leaves the depth buffer alone, so the front mesh, drawn after it, still wins by depth.
            const C1Route route = C1Route.TransparentQueueMeshes;
            BuildKit(route);
            var scene = BuildOverhang(route, withBackOverlays: false);
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var backKey = layout.SortKeyOf(new BuildingLocationId(3));
            var frontKey = layout.SortKeyOf(new BuildingLocationId(6));
            Assert.That(InterleaveOrder(backKey), Is.GreaterThan(MeshOrder(backKey)).And.LessThan(MeshOrder(frontKey)), "the interleave order lies strictly between the two rows' mesh orders");
            var gantry = new Color32(255, 128, 255, 255);
            var slice = AddElement(route, Element.Effect, scene.BackPlate + new Vector2(0f, 1.8f), 3.6f, backKey, gantry);
            var renderer = slice.GetComponent<SpriteRenderer>();
            renderer.sortingLayerName = MeshLayer;
            renderer.sortingOrder = InterleaveOrder(backKey);
            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            AssertColour(probe(scene.BackPlate + new Vector2(0f, 3.2f)), gantry, "the sprite is over the back mesh where the front mesh does not reach");
            AssertColour(probe(scene.BackPlate + new Vector2(0f, 1.0f)), new Color32(220, 120, 0, 255), "the front mesh is over the sprite where they overlap");

            // Negative control: the same sprite above the front mesh's order covers the front mesh.
            renderer.sortingOrder = MeshOrder(frontKey) + 1;
            yield return Render();
            probe = lastProbe;
            AssertColour(probe(scene.BackPlate + new Vector2(0f, 1.0f)), gantry, "control: a sprite ordered above the front mesh covers it");
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 4. the cue overlay and hit-testing do not depend on the renderer (look-profile rule 7)
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnityTest]
        public IEnumerator TapResolutionAndTheOrthographicProjectionAreIdenticalUnderTheShippedAndTheUniversalRenderer()
        {
            BuildKit(C1Route.TransparentQueueMeshes);
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var points = new List<Vector2>();
            for (var id = 0; id < layout.LocationCount; id++)
            {
                var plate = layout.PlateCentreOf(new BuildingLocationId(id));
                points.Add(plate);
                points.Add(plate + new Vector2(0.4f, 0.9f));
                points.Add(plate + new Vector2(-1.3f, 0.2f));
                points.Add(layout.MachineRectOf(new BuildingLocationId(id)).center + new Vector2(0f, 0.8f));
            }

            string Snapshot()
            {
                var builder = new StringBuilder();
                foreach (var point in points)
                {
                    var source = WorldTapResolver.Resolve(layout, null, point, out var target);
                    builder.Append(source).Append(':').Append(source == WorldTapSource.None ? -1 : target.Value).Append(';');
                    var screen = camera.WorldToScreenPoint(new Vector3(point.x, point.y, 0f));
                    builder.Append(Mathf.RoundToInt(screen.x)).Append(',').Append(Mathf.RoundToInt(screen.y)).Append('|');
                }

                return builder.ToString();
            }

            var underUniversal = Snapshot();
            QualitySettings.renderPipeline = previousPipeline;
            yield return null;
            yield return null;
            var underShipped = Snapshot();
            Assert.That(underUniversal, Is.EqualTo(underShipped), "tap resolution and the camera projection are plain CPU math over the layout; the renderer does not change them");
            Assert.That(underShipped, Does.Contain("Machine"), "the sample really hits machines");
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 5. the 2D floor: the same pixels under the Universal renderer, and a lit variant that reacts to light
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnityTest]
        public IEnumerator TheUnlitF006FloorSpriteRendersTheSameUnderTheUniversalRendererAsUnderTheShipped2DRenderer()
        {
            BuildKit(C1Route.TransparentQueueMeshes);
            var deck = AssetDatabase.LoadAssetAtPath<Sprite>(DeckSpritePath);
            Assert.That(deck, Is.Not.Null, DeckSpritePath);
            var floor = Track(new GameObject("floor"));
            floor.transform.localScale = Vector3.one * 3f;
            var renderer = floor.AddComponent<SpriteRenderer>();
            renderer.sprite = deck;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingLayerName = FloorBaseLayer;

            yield return Render();
            Func<Vector2, Color32> universalProbe = lastProbe;
            var universal = new Color32[9];
            var offsets = new[] { new Vector2(-1.5f, -0.6f), new Vector2(0f, -0.6f), new Vector2(1.5f, -0.6f), new Vector2(-1.5f, 0f), new Vector2(0f, 0f), new Vector2(1.5f, 0f), new Vector2(-1.5f, 0.6f), new Vector2(0f, 0.6f), new Vector2(1.5f, 0.6f) };
            for (var i = 0; i < offsets.Length; i++)
            {
                universal[i] = universalProbe(offsets[i]);
            }

            QualitySettings.renderPipeline = previousPipeline;
            yield return Render();
            Func<Vector2, Color32> shippedProbe = lastProbe;
            var visible = 0;
            for (var i = 0; i < offsets.Length; i++)
            {
                var shipped = shippedProbe(offsets[i]);
                Assert.That(Mathf.Abs(universal[i].r - shipped.r) + Mathf.Abs(universal[i].g - shipped.g) + Mathf.Abs(universal[i].b - shipped.b), Is.LessThanOrEqualTo(6),
                    "floor pixel " + i + ": universal " + Describe(universal[i]) + " vs 2D renderer " + Describe(shipped));
                if (shipped.r + shipped.g + shipped.b > 30)
                {
                    visible++;
                }
            }

            Assert.That(visible, Is.GreaterThanOrEqualTo(3), "the probe points actually hit floor art (not the black clear colour)");
        }

        [UnityTest]
        public IEnumerator TheLitFloorVariantTakesTheKeyLightAndTheLampsWhileTheUnlitOneDoesNot()
        {
            BuildKit(C1Route.TransparentQueueMeshes);
            var litMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitSpriteMaterialPath);
            Assert.That(litMaterial, Is.Not.Null, LitSpriteMaterialPath);
            var lit = Track(new Material(litMaterial));
            var deck = AssetDatabase.LoadAssetAtPath<Sprite>(DeckSpritePath);

            var floor = Track(new GameObject("lit floor"));
            floor.transform.localScale = Vector3.one * 3f;
            var renderer = floor.AddComponent<SpriteRenderer>();
            renderer.sprite = whiteSprite;
            renderer.color = new Color32(200, 200, 200, 255);
            renderer.sharedMaterial = lit;
            renderer.sortingLayerName = FloorBaseLayer;
            floor.transform.localScale = new Vector3(20f, 20f, 1f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            var lamp = Track(new GameObject("lamp"));
            lamp.transform.position = new Vector3(-6f, 0f, -1.5f);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Color.white;
            light.intensity = 2f;
            light.range = 5f;
            light.shadows = LightShadows.None;

            yield return Render();
            Func<Vector2, Color32> probe = lastProbe;
            var nearLamp = probe(new Vector2(-6f, 0f));
            var farFromLamp = probe(new Vector2(6f, 0f));
            Assert.That(nearLamp.r, Is.GreaterThan(farFromLamp.r + 15), "the lit floor is brighter next to a lamp: " + Describe(nearLamp) + " vs " + Describe(farFromLamp));

            // The unlit floor is exactly the sprite colour everywhere, lamp or not.
            renderer.sharedMaterial = spriteMaterial;
            yield return Render();
            probe = lastProbe;
            AssertColour(probe(new Vector2(-6f, 0f)), new Color32(200, 200, 200, 255), "unlit floor next to the lamp");
            AssertColour(probe(new Vector2(6f, 0f)), new Color32(200, 200, 200, 255), "unlit floor far from the lamp");
            Assert.That(deck, Is.Not.Null);
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 6. the key light puts the three visible faces into light, mid and shade (brief section 5, pure maths on the spike rotation)
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [Test]
        public void TheDuskKeyLightsTheTopFaceTheScreenLeftFaceAndTheScreenRightFaceInDifferentBands()
        {
            var e = ElevationDegrees * Mathf.Deg2Rad;
            var up = new Vector3(0f, Mathf.Cos(e), -Mathf.Sin(e));
            var towardCamera = new Vector3(0f, -Mathf.Sin(e), -Mathf.Cos(e));
            var azimuth = -100f * Mathf.Deg2Rad;
            var elevation = 40f * Mathf.Deg2Rad;
            var toLight = (Mathf.Cos(elevation) * (Mathf.Cos(azimuth) * towardCamera + Mathf.Sin(azimuth) * Vector3.right) + Mathf.Sin(elevation) * up).normalized;

            var rotation = GroundRotation();
            var top = rotation * Vector3.up;
            Assert.That(Vector3.Dot(top, up), Is.EqualTo(1f).Within(1e-4f), "the model's up axis lies on the ground normal");
            var facing = new List<Vector3>();
            foreach (var local in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var world = rotation * local;
                if (world.z < -0.01f)
                {
                    facing.Add(world);
                }
            }

            Assert.That(facing.Count, Is.EqualTo(2), "two side faces turn towards the camera");
            facing.Sort((a, b) => a.x.CompareTo(b.x));
            var left = Mathf.Max(0f, Vector3.Dot(facing[0], toLight));
            var right = Mathf.Max(0f, Vector3.Dot(facing[1], toLight));
            var topLight = Mathf.Max(0f, Vector3.Dot(top, toLight));
            TestContext.Out.WriteLine("N.L top=" + topLight.ToString("F3", CultureInfo.InvariantCulture) + " screen-left=" + left.ToString("F3", CultureInfo.InvariantCulture) + " screen-right=" + right.ToString("F3", CultureInfo.InvariantCulture));
            Assert.That(topLight, Is.GreaterThan(0.55f), "the top face is in the light band (threshold 0.55)");
            Assert.That(left, Is.InRange(0.15f, 0.55f), "the screen-left face is in the mid band (0.15 to 0.55)");
            Assert.That(right, Is.LessThan(0.15f), "the screen-right face is in the shade band (below 0.15)");
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 7. SetPass and batch counts per configuration (Editor proxy on the Windows host; the device gate has its own numbers)
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [UnityTest]
        public IEnumerator SetPassAndBatchCountsOfTheSpikeConfigurationsAreRecorded()
        {
            var report = new StringBuilder();
            report.AppendLine("configuration\tsetpass\tdraw_calls\tbatches\ttriangles");
            var configurations = new[]
            {
                ("shipped-2d-renderer unlit floor + overlays (no mesh)", false, false, false),
                ("universal unlit floor + overlays", true, false, false),
                ("universal unlit floor + overlays + mesh + 4 lamps", true, false, true),
                ("universal lit floor + overlays + mesh + 4 lamps", true, true, true),
            };
            foreach (var (name, universal, litFloor, withMesh) in configurations)
            {
                QualitySettings.renderPipeline = universal ? devPipeline : previousPipeline;
                yield return null;
                yield return null;
                var holder = Track(new GameObject("stats " + name));
                BuildKit(C1Route.TransparentQueueMeshes);
                var materialForFloor = litFloor ? Track(new Material(AssetDatabase.LoadAssetAtPath<Material>(LitSpriteMaterialPath))) : spriteMaterial;
                var deck = AssetDatabase.LoadAssetAtPath<Sprite>(DeckSpritePath);
                for (var row = 0; row < 9; row++)
                {
                    for (var column = 0; column < 5; column++)
                    {
                        var floor = Track(new GameObject("tile"));
                        floor.transform.SetParent(holder.transform, false);
                        floor.transform.position = new Vector3((column - 2) * 2.9f + (row & 1) * 1.45f, (row - 4) * 1.1f, 0f);
                        var renderer = floor.AddComponent<SpriteRenderer>();
                        renderer.sprite = deck;
                        renderer.sharedMaterial = materialForFloor;
                        renderer.sortingLayerName = row % 2 == 0 ? "WorldBase" : "WorldDeck";
                    }
                }

                AddElement(C1Route.TransparentQueueMeshes, Element.Marker, new Vector2(1f, 1f), 0.8f, 1);
                AddElement(C1Route.TransparentQueueMeshes, Element.Frame, new Vector2(0f, 0f), 2.0f, 1);
                if (withMesh)
                {
                    var mesh = AddElement(C1Route.TransparentQueueMeshes, Element.Mesh, new Vector2(0f, 0f), 1.7f, 1);
                    mesh.transform.localScale = new Vector3(1.9f, 1.6f, 1.9f);
                    var toon = AssetDatabase.LoadAssetAtPath<Material>(ToonMaterialPath);
                    var toonInstance = Track(new Material(toon) { renderQueue = (int)RenderQueue.Transparent });
                    mesh.GetComponent<MeshRenderer>().sharedMaterial = toonInstance;
                    for (var lamp = 0; lamp < 4; lamp++)
                    {
                        var lampObject = Track(new GameObject("lamp " + lamp));
                        lampObject.transform.position = new Vector3(-1.5f + lamp, 0.8f, -1.2f);
                        var light = lampObject.AddComponent<Light>();
                        light.type = LightType.Point;
                        light.range = 3f;
                        light.intensity = 1.2f;
                        light.shadows = LightShadows.None;
                    }
                }

                using (var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
                using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
                using (var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
                {
                    for (var frame = 0; frame < 8; frame++)
                    {
                        yield return null;
                    }

                    report.AppendLine(name + "\t" + setPass.LastValue + "\t" + draws.LastValue + "\t" + batches.LastValue + "\t" + triangles.LastValue);
                }

                if (camera != null)
                {
                    camera.targetTexture = null;
                }

                if (target != null)
                {
                    target.Release();
                    Object.DestroyImmediate(target);
                    target = null;
                }

                Object.DestroyImmediate(holder);
            }

            TestContext.Out.WriteLine(report.ToString());
            var outPath = Environment.GetEnvironmentVariable("IDLEFACTORY_C1_OUT");
            if (!string.IsNullOrEmpty(outPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
                File.WriteAllText(outPath, report.ToString());
            }

            Assert.That(report.ToString().Split('\n').Length, Is.GreaterThan(4));
        }

        // ----------------------------------------------------------------------------------------------------------------------------------------------
        // 8. SRP Batcher compatibility of the two spike shaders (editor shader utility, read by reflection because the method is internal)
        // ----------------------------------------------------------------------------------------------------------------------------------------------
        [TestCase("Assets/IdleFactory/DevTools/Rendering/F007CSpikeToon.shader")]
        [TestCase("Assets/IdleFactory/DevTools/Rendering/F007CSpikeLitSprite.shader")]
        public void TheSpikeShadersAreSrpBatcherCompatible(string shaderPath)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            Assert.That(shader, Is.Not.Null, shaderPath);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, shaderPath + " compiles");
            var method = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null)
            {
                Assert.Inconclusive("ShaderUtil.GetSRPBatcherCompatibilityCode is not available in this editor");
                return;
            }

            var code = (int)method.Invoke(null, new object[] { shader, 0 });
            Assert.That(code, Is.EqualTo(0), shaderPath + " SRP Batcher compatibility code (0 is compatible)");
        }
    }
}
#endif

using System.Collections.Generic;
using System.Linq;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T626 (F007 direction C; FR-008, FR-010): the pure data and rules of the mesh look, below the engine boundary: the per-profile sort-order table (F2), the S3 mesh depth formula and its
    /// margin invariant, the lamp allocation of owner decision Q7 with its crossfade, the lit-floor chunk plan of owner decision G2, the Miner motion, and the N1 renderer problem of a profile.
    /// </summary>
    public sealed class MeshLookDataTests
    {
        // ---------------------------------------------------------------------------------------------- F2: the per-profile sort-order table

        [Test]
        public void TheSortTableOfCRisesBlobMeshMarkerEffectFrameIndicatorAndIsSoundForTheLargestSortKey()
        {
            var table = SortOrderTable.ForPrototypeC();
            Assert.That(table.FirstProblem(), Is.Null);
            for (var key = 0; key <= 3; key++)
            {
                Assert.That(table.BlobOrder, Is.LessThan(table.MeshOrder(key)), "the blob is below every mesh");
                Assert.That(table.MeshOrder(key), Is.LessThan(table.InterleaveOrder(key)));
                Assert.That(table.InterleaveOrder(key), Is.LessThan(table.MeshOrder(key + 1)), "a 2D sprite can sit between two rows");
            }

            // Category-major: every marker of every row is below every effect, below every frame, below every indicator (a front-row marker never covers a back-row indicator).
            var rows = Enumerable.Range(0, 4).ToArray();
            Assert.That(rows.Max(table.MeshOrder), Is.LessThan(rows.Min(table.MarkerOrder)));
            Assert.That(rows.Max(table.MarkerOrder), Is.LessThan(rows.Min(table.EffectOrder)));
            Assert.That(rows.Max(table.EffectOrder), Is.LessThan(rows.Min(table.FrameOrder)));
            Assert.That(rows.Max(table.FrameOrder), Is.LessThan(rows.Min(table.IndicatorOrder)));
            Assert.That(table.MeshOrder(table.MaxSortKey), Is.LessThan(table.MarkerOrder(0)), "the band of the mesh rows never reaches the markers");
        }

        [Test]
        public void TheEffectMovesOntoTheOverlayLayerBetweenMarkerAndFrameWhichTheShippedEffectsLayerCannotDo()
        {
            Assert.That(SortOrderTable.ForPrototypeC().OverlayLayer, Is.EqualTo("Overlay"));
            Assert.That(SortOrderTable.ForPrototypeC().MeshLayer, Is.EqualTo("Default"));
            var onEffects = new SortOrderTable();
            var serialized = new UnityEditor.SerializedObject(ScriptableObject.CreateInstance<LookProfile>());
            Assert.That(serialized, Is.Not.Null);
            var json = JsonUtility.ToJson(onEffects).Replace("\"overlayLayer\":\"Overlay\"", "\"overlayLayer\":\"Effects\"");
            var bad = JsonUtility.FromJson<SortOrderTable>(json);
            Assert.That(bad.FirstProblem(), Does.Contain("Effects"), "F2: the shipped Effects layer sorts above the selection frame");
        }

        [Test]
        public void ATableWhoseCategoriesDoNotRiseOrWhoseBandsCollideIsRejected()
        {
            var json = JsonUtility.ToJson(SortOrderTable.ForPrototypeC());
            var markerBelowMesh = JsonUtility.FromJson<SortOrderTable>(json.Replace("\"markerOrderBase\":1000", "\"markerOrderBase\":-5"));
            Assert.That(markerBelowMesh.FirstProblem(), Is.Not.Null);
            var effectInMarkerBand = JsonUtility.FromJson<SortOrderTable>(json.Replace("\"effectOrderBase\":2000", "\"effectOrderBase\":1010"));
            Assert.That(effectInMarkerBand.FirstProblem(), Does.Contain("band"));
            var blobAboveMesh = JsonUtility.FromJson<SortOrderTable>(json.Replace("\"blobOrder\":-100", "\"blobOrder\":50"));
            Assert.That(blobAboveMesh.FirstProblem(), Is.Not.Null);
        }

        // ---------------------------------------------------------------------------------------------- S3: the mesh depth

        [Test]
        public void TheMeshDepthFollowsThePlatePositionByTheFormulaAndNeverIsAHandSetConstant()
        {
            var depth = MeshDepthSettings.ForPrototypeC();
            Assert.That(depth.FirstProblem(), Is.Null);
            var cot = 1f / Mathf.Tan(depth.ElevationDegrees * Mathf.Deg2Rad);
            Assert.That(cot, Is.EqualTo(1.7320508f).Within(1e-4f), "a 2:1 plate has a 30 degree elevation: cot = sqrt(3)");
            Assert.That(depth.DepthFor(5f, 5f), Is.EqualTo(depth.ZBase), "the front row sits at zBase");
            Assert.That(depth.DepthFor(7.25f, 5f), Is.EqualTo(depth.ZBase + 2.25f * cot).Within(1e-4f), "one row of the F006 pitch further back");
            Assert.That(depth.DepthPerRow(2.25f), Is.EqualTo(2.25f * cot).Within(1e-4f));

            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var plates = Enumerable.Range(0, layout.LocationCount).Select(i => new { Id = new BuildingLocationId(i) }).Select(x => new { Y = layout.PlateCentreOf(x.Id).y, Key = layout.SortKeyOf(x.Id) }).ToArray();
            var yFront = plates.Min(p => p.Y);
            var byKey = plates.GroupBy(p => p.Key).OrderBy(g => g.Key).ToArray();
            Assert.That(byKey.Length, Is.GreaterThanOrEqualTo(2));
            // The sort key counts rows from the back (0): a front row has the higher key and draws later, and it lies nearer (smaller depth).
            for (var i = 1; i < byKey.Length; i++)
            {
                var back = byKey[i - 1].Min(p => depth.DepthFor(p.Y, yFront));
                var front = byKey[i].Max(p => depth.DepthFor(p.Y, yFront));
                Assert.That(front, Is.LessThan(back), "a row with the higher sort key (in front) lies nearer than the row behind it, so the depth buffer and the sort order agree (C1 spike section 3)");
            }

            foreach (var p in plates)
            {
                Assert.That(depth.DepthFor(p.Y, yFront), Is.GreaterThanOrEqualTo(depth.ZBase - 1e-4f));
            }
        }

        [Test]
        public void ZBaseKeepsTheTopOfTheTallestMeshBehindTheSpritePlaneWithTheMargin()
        {
            var depth = MeshDepthSettings.ForPrototypeC();
            var sin = Mathf.Sin(depth.ElevationDegrees * Mathf.Deg2Rad);
            Assert.That(depth.MinimumZBase, Is.EqualTo(depth.MaxMeshHeight * sin + depth.Margin).Within(1e-5f));
            Assert.That(depth.ZBase, Is.GreaterThanOrEqualTo(depth.MinimumZBase), "zBase >= maxMeshHeight x sin(e) + margin");
            // The top of a mesh of the full height lies at root depth minus height x sin(e): it stays at least the margin behind the plane at z = 0 for every row.
            Assert.That(depth.ZBase - depth.MaxMeshHeight * sin, Is.GreaterThanOrEqualTo(depth.Margin - 1e-5f));

            var low = JsonUtility.FromJson<MeshDepthSettings>(JsonUtility.ToJson(depth).Replace("\"zBase\":4", "\"zBase\":1"));
            Assert.That(low.FirstProblem(), Does.Contain("zBase"), "a zBase below the minimum is a profile problem");
            var flat = JsonUtility.FromJson<MeshDepthSettings>(JsonUtility.ToJson(depth).Replace("\"elevationDegrees\":30", "\"elevationDegrees\":0"));
            Assert.That(flat.FirstProblem(), Does.Contain("elevation"));
        }

        [Test]
        public void TheGroundRotationLaysTheModelOnTheDimetricGround()
        {
            var depth = MeshDepthSettings.ForPrototypeC();
            var up = depth.GroundRotation() * Vector3.up;
            Assert.That(up.y, Is.EqualTo(Mathf.Cos(30f * Mathf.Deg2Rad)).Within(1e-4f));
            Assert.That(up.z, Is.EqualTo(-Mathf.Sin(30f * Mathf.Deg2Rad)).Within(1e-4f), "the up axis tilts towards the camera");
        }

        // ---------------------------------------------------------------------------------------------- Q7: the lamp allocation

        private static LampCandidate Lamp(int id, float distance, float level = 1f, bool depot = false, bool selected = false, int sortKey = 0) =>
            new LampCandidate(id, depot, selected, level, distance, sortKey);

        [Test]
        public void TheDepotThenTheSelectedMachineThenTheRunningMachinesNearestTheCameraCentreGetTheFourLamps()
        {
            var candidates = new List<LampCandidate> { Lamp(1, 9f), Lamp(2, 1f), Lamp(3, 5f), Lamp(4, 2f), Lamp(5, 3f), Lamp(99, 8f, depot: true), Lamp(6, 7f, selected: true) };
            var chosen = new List<int>();
            Assert.That(LampAllocator.Allocate(candidates, chosen), Is.EqualTo(4));
            Assert.That(chosen, Is.EqualTo(new[] { 99, 6, 2, 4 }), "depot, selected, then the nearest running machines by distance");
        }

        [Test]
        public void ALampWithItsLightsOffIsNeverARealLightAndTheDepotNeedsLightsOnToo()
        {
            var candidates = new List<LampCandidate> { Lamp(1, 1f, level: 0f), Lamp(2, 2f), Lamp(99, 5f, level: 0f, depot: true), Lamp(3, 9f, level: 0f, selected: true) };
            var chosen = new List<int>();
            LampAllocator.Allocate(candidates, chosen);
            Assert.That(chosen, Is.EqualTo(new[] { 2 }), "stopped machines are emissive-only (lights off) and the depot lamp is a real light only while it is on");
        }

        [Test]
        public void TheAllocationIsDeterministicBreaksTiesByTheSortKeyAndTheIdAndNeverExceedsFour()
        {
            var tied = new List<LampCandidate> { Lamp(10, 2f, sortKey: 2), Lamp(11, 2f, sortKey: 0), Lamp(12, 2f, sortKey: 0), Lamp(13, 2f, sortKey: 1), Lamp(14, 2f, sortKey: 3), Lamp(15, 2f, sortKey: 0) };
            var first = new List<int>();
            var second = new List<int>();
            LampAllocator.Allocate(tied, first);
            tied.Reverse();
            LampAllocator.Allocate(tied, second);
            Assert.That(first, Is.EqualTo(second), "the order of the input does not matter");
            Assert.That(first, Is.EqualTo(new[] { 11, 12, 15, 13 }), "ties: lower sort key (front row), then lower id");

            var many = Enumerable.Range(0, 13).Select(i => Lamp(i, i)).ToList();
            Assert.That(LampAllocator.Allocate(many, first), Is.EqualTo(LampAllocator.Capacity));
            Assert.That(LampAllocator.Capacity, Is.EqualTo(4));
        }

        [Test]
        public void ADepotAndASelectedDepotAreCountedOnce()
        {
            var candidates = new List<LampCandidate> { Lamp(99, 0f, depot: true, selected: true), Lamp(1, 1f) };
            var chosen = new List<int>();
            LampAllocator.Allocate(candidates, chosen);
            Assert.That(chosen, Is.EqualTo(new[] { 99, 1 }));
        }

        [Test]
        public void ThePriorityHoldsAsTheSelectionMovesAndMachinesStopWithTwelveMachinesAndADepot()
        {
            var machines = Enumerable.Range(0, 12).Select(i => Lamp(i, i + 1f)).ToList();
            machines.Add(Lamp(100, 0f, depot: true));
            var chosen = new List<int>();
            LampAllocator.Allocate(machines, chosen);
            Assert.That(chosen, Is.EqualTo(new[] { 100, 0, 1, 2 }));

            machines[10] = Lamp(10, 11f, selected: true);
            LampAllocator.Allocate(machines, chosen);
            Assert.That(chosen, Is.EqualTo(new[] { 100, 10, 0, 1 }), "the selected machine takes the second place");

            machines[0] = Lamp(0, 1f, level: 0f);
            LampAllocator.Allocate(machines, chosen);
            Assert.That(chosen, Is.EqualTo(new[] { 100, 10, 1, 2 }), "a machine that stops gives its place to the next nearest running machine");
        }

        [Test]
        public void TheLampLevelOfAStateIsFullWhenRunningDimmedWhenPausedAndOffWhenStopped()
        {
            Assert.That(MachineLampLevel.For(MachineVisualState.Running), Is.EqualTo(1f));
            Assert.That(MachineLampLevel.For(MachineVisualState.Paused), Is.EqualTo(MachineLampLevel.Dimmed).And.GreaterThan(0f).And.LessThan(1f));
            foreach (var state in new[] { MachineVisualState.Waiting, MachineVisualState.MissingInput, MachineVisualState.StorageFull, MachineVisualState.Inactive })
            {
                Assert.That(MachineLampLevel.For(state), Is.Zero, state.ToString());
            }
        }

        [Test]
        public void ALampCrossfadesInAtMostAQuarterSecondAndInstantlyWithReducedMotion()
        {
            var level = 0f;
            var elapsed = 0f;
            while (level < 1f && elapsed < 1f)
            {
                level = LampFade.Step(level, 1f, 1f / 60f, false);
                elapsed += 1f / 60f;
            }

            Assert.That(level, Is.EqualTo(1f));
            Assert.That(elapsed, Is.LessThanOrEqualTo(LampFade.MaxSeconds + 1f / 60f + 1e-4f));
            Assert.That(LampFade.MaxSeconds, Is.LessThanOrEqualTo(0.25f));
            Assert.That(LampFade.Step(0f, 1f, 1f / 60f, true), Is.EqualTo(1f), "reduced motion: instant");
            Assert.That(LampFade.Step(1f, 0f, 0.001f, true), Is.Zero);
            Assert.That(LampFade.Step(0.5f, 0.5f, 1f / 60f, false), Is.EqualTo(0.5f), "constant intensity: no pulse, no flicker");
        }

        // ---------------------------------------------------------------------------------------------- G2: the lit-floor chunk plan

        [Test]
        public void AChunkReadsTheLampLoopOnlyWhenALampReachesItThroughTheFloorPlane()
        {
            var chunk = new Rect(0f, 0f, 4f, 4f);
            Assert.That(LitFloorChunkPlan.LampReaches(chunk, 2f, 2f, 1.2f, 3.2f), Is.True, "a lamp above the chunk");
            Assert.That(LitFloorChunkPlan.LampReaches(chunk, 6f, 2f, 1.2f, 3.2f), Is.True, "2 units from the edge: the circle on the floor has radius sqrt(3.2^2 - 1.2^2) = 2.97");
            Assert.That(LitFloorChunkPlan.LampReaches(chunk, 7.5f, 2f, 1.2f, 3.2f), Is.False, "3.5 units from the edge is out of reach");
            Assert.That(LitFloorChunkPlan.LampReaches(chunk, 2f, 2f, 3.2f, 3.2f), Is.False, "a lamp as high as its range lights no floor");
        }

        [Test]
        public void EveryChunkSeesAtMostTheFourPoolLampsSoForwardsFourLightLimitNeverDropsOne()
        {
            var positions = new List<Vector2> { new Vector2(1f, 1f), new Vector2(2f, 2f), new Vector2(3f, 1f), new Vector2(2f, 3f), new Vector2(2.5f, 2.5f), new Vector2(1.5f, 1.5f) };
            var levels = new List<float> { 1f, 1f, 1f, 1f, 1f, 1f };
            var mask = LitFloorChunkPlan.LampMask(new Rect(0f, 0f, 4f, 4f), positions, levels, 1.2f, 3.2f);
            Assert.That(LitFloorChunkPlan.LampCount(mask), Is.EqualTo(4), "only the first four lamps of the pool are read, the pool never holds more");
            Assert.That(mask & ~0xF, Is.Zero);
            levels[1] = 0f;
            Assert.That(LitFloorChunkPlan.LampCount(LitFloorChunkPlan.LampMask(new Rect(0f, 0f, 4f, 4f), positions, levels, 1.2f, 3.2f)), Is.EqualTo(3), "a lamp at level 0 is not read");
        }

        [Test]
        public void TheVariantSwitchAtAChunkEdgeShowsNoSeamBecauseALampBeyondItsRangeAddsExactlyZero()
        {
            // The key chunk and the lamp chunk agree wherever the lamp does not reach: the lamp mask is 0 exactly where the lamp's floor circle misses the chunk, and a point of that chunk
            // is at least radius away from the lamp, where the point light's range attenuation is 0 (Unity's smooth range window reaches 0 at the range).
            var lamp = new Vector2(0f, 0f);
            const float hover = 1.2f;
            const float range = 3.2f;
            var radius = Mathf.Sqrt(range * range - hover * hover);
            for (var x = -8f; x <= 8f; x += 0.5f)
            {
                var chunk = new Rect(x, -2f, 2f, 4f);
                var reaches = LitFloorChunkPlan.LampReaches(chunk, lamp.x, lamp.y, hover, range);
                var nearest = Mathf.Clamp(lamp.x, chunk.xMin, chunk.xMax);
                var closest = new Vector2(nearest, Mathf.Clamp(lamp.y, chunk.yMin, chunk.yMax));
                var distance3d = Mathf.Sqrt((closest - lamp).sqrMagnitude + hover * hover);
                if (!reaches)
                {
                    Assert.That(distance3d, Is.GreaterThanOrEqualTo(range - 1e-3f), "x " + x + ": a chunk that reads no lamp lies beyond the lamp's range everywhere");
                    Assert.That(Mathf.Sqrt((closest - lamp).sqrMagnitude), Is.GreaterThanOrEqualTo(radius - 1e-3f));
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- the Miner motion

        // Direction B's carriage table (miner_render.py carriage_s, 14 frames at 8 fps), written out so that the continuous form can be checked against it at every whole frame.
        private static float BCarriageS(int frame)
        {
            const float sMin = 0.52f;
            const float sMax = 1.0f;
            if (frame < 2)
            {
                return sMax;
            }

            if (frame < 7)
            {
                var t = (frame - 1) / 5.0f;
                return sMax - (sMax - sMin) * (t * t * (3 - 2 * t));
            }

            var u = (frame - 6) / 7.0f;
            return sMin + (sMax - sMin) * u;
        }

        [Test]
        public void TheCarriageEqualsDirectionBsFrameTableAtEveryWholeFrameAndFrameZeroIsTheLoweredPose()
        {
            Assert.That(MinerMotion.Frames, Is.EqualTo(14));
            Assert.That(MinerMotion.LoopMilliseconds, Is.EqualTo(2450), "R1 (T655): 14 frames at 5.71 fps, the T626 1750 ms loop slowed by 1.4 (the owner asked for somewhat slower)");
            for (var frame = 0; frame < MinerMotion.Frames; frame++)
            {
                Assert.That(MinerMotion.CarriageS(frame), Is.EqualTo(BCarriageS(frame)).Within(1e-5f), "frame " + frame);
            }

            Assert.That(MinerMotion.CarriageS(0), Is.EqualTo(MinerMotion.SMax));
            Assert.That(MinerMotion.SMin, Is.EqualTo(0.52f));
            Assert.That(MinerMotion.SMax, Is.EqualTo(1f));
        }

        [Test]
        public void TheMotionIsContinuousClosesTheLoopAndIsSlowOnTheBiteAndFastOnTheRelease()
        {
            var previous = MinerMotion.CarriageS(0f);
            var worstStep = 0f;
            for (var ms = 1; ms <= MinerMotion.LoopMilliseconds; ms++)
            {
                var s = MinerMotion.CarriageS(MinerMotion.FramePosition(ms));
                worstStep = Mathf.Max(worstStep, Mathf.Abs(s - previous));
                previous = s;
            }

            Assert.That(worstStep, Is.LessThan(0.005f), "no pop: the carriage never jumps between two milliseconds");
            Assert.That(MinerMotion.CarriageS(MinerMotion.FramePosition(MinerMotion.LoopMilliseconds)), Is.EqualTo(MinerMotion.CarriageS(0f)), "the loop closes");
            var release = Mathf.Abs(MinerMotion.CarriageS(3.5f) - MinerMotion.CarriageS(2.5f));
            var bite = Mathf.Abs(MinerMotion.CarriageS(9.5f) - MinerMotion.CarriageS(8.5f));
            Assert.That(release, Is.GreaterThan(bite * 1.5f), "the release (retract) is faster than the feed (bite)");
            MinerMotion.Pose(MinerMotion.LoopMilliseconds * 3, false, out var s0, out var spin0);
            Assert.That(spin0, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(s0, Is.EqualTo(MinerMotion.SMax).Within(1e-4f));
        }

        [Test]
        public void ReducedMotionShowsFrameZeroAtEveryTime()
        {
            foreach (var ms in new long[] { 0, 333, 875, 1500, 99999 })
            {
                MinerMotion.Pose(ms, true, out var s, out var spin);
                Assert.That(s, Is.EqualTo(MinerMotion.SMax), "t " + ms);
                Assert.That(spin, Is.Zero, "t " + ms);
            }
        }

        // ---------------------------------------------------------------------------------------------- N1: the renderer of a profile

        [Test]
        public void AProfileThatNamesTheUniversalRendererWithoutItsDevAssetHasTheCodedRendererProblemAndA2DProfileNever()
        {
            var catalog = new PresentationSpriteCatalog();
            var profile = LookProfile.Create(LookProfile.PrototypeCId, true, catalog, null);
            profile.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
            Assert.That(profile.RendererProblem(), Does.StartWith(LookProfile.RendererMissingCode));
            Assert.That(profile.RendererProblem(), Does.Contain("F007-C"));
            Assert.That(profile.FirstProblem(), Is.Null, "the profile itself is sound: the renderer problem is separate, so no profile is replaced (rule 3)");
            profile.ConfigureRendering(LookWorldRenderer.Renderer2D, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
            Assert.That(profile.RendererProblem(), Is.Null);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void AProfileWithAMeshSetNeedsASoundSortTableAndSoundDepthData()
        {
            var prefab = new GameObject("prefab");
            var profile = LookProfile.Create(LookProfile.PrototypeCId, true, new PresentationSpriteCatalog(), null);
            profile.ConfigureMeshes(new[] { prefab }, null, null, null);
            Assert.That(profile.FirstProblem(), Does.Contain("sort-order"));
            profile.ConfigureMeshes(new[] { prefab }, null, SortOrderTable.ForPrototypeC(), null);
            Assert.That(profile.FirstProblem(), Does.Contain("depth"));
            profile.ConfigureMeshes(new[] { prefab }, null, SortOrderTable.ForPrototypeC(), MeshDepthSettings.ForPrototypeC());
            Assert.That(profile.FirstProblem(), Is.Null);
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(prefab);
        }
    }
}

using IdleFactory.DevTools;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>T632: the pure parts of the W007-D performance driver (options, the fixed camera path, the frame statistics). The Unity-facing driver is exercised on the devices.</summary>
    public sealed class W007DPlanTests
    {
        [Test]
        public void OptionsDefaultsApplyForEmptyOrUnknownText()
        {
            var options = W007DOptions.Parse("   bogus=1 warmup=x window=0 windows=-2");
            Assert.AreEqual(30f, options.WarmupSeconds);
            Assert.AreEqual(60f, options.WindowSeconds);
            Assert.AreEqual(1, options.Windows);
            Assert.IsFalse(options.QuitAtEnd);
            Assert.IsTrue(options.HideOverlay);
            Assert.IsTrue(options.DriveCamera);
            Assert.IsTrue(options.CaptureTimings);
        }

        [Test]
        public void OptionsParseEveryKey()
        {
            var options = W007DOptions.Parse("warmup=12.5 window=45 windows=10 quit=1 overlay=on cam=0 gpu=0");
            Assert.AreEqual(12.5f, options.WarmupSeconds);
            Assert.AreEqual(45f, options.WindowSeconds);
            Assert.AreEqual(10, options.Windows);
            Assert.IsTrue(options.QuitAtEnd);
            Assert.IsFalse(options.HideOverlay);
            Assert.IsFalse(options.DriveCamera);
            Assert.IsFalse(options.CaptureTimings);
        }

        [Test]
        public void LocateStaysOffWithoutArgumentOrFile()
        {
            Assert.IsNull(W007DOptions.Locate(new[] { "game.exe" }, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "w007d-no-such-dir")));
            Assert.AreEqual("warmup=5", W007DOptions.Locate(new[] { "game.exe", "-w007d", "warmup=5" }, null));
            Assert.AreEqual(string.Empty, W007DOptions.Locate(new[] { "game.exe", "-w007d" }, null));
        }

        [Test]
        public void ZoomStopsAreDistinctAndOrdered()
        {
            CollectionAssert.AreEqual(new[] { 3 }, W007DPath.ZoomStops(3, 3));
            CollectionAssert.AreEqual(new[] { 2, 3 }, W007DPath.ZoomStops(2, 3));
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, W007DPath.ZoomStops(1, 4));
            CollectionAssert.AreEqual(new[] { 1, 3, 5 }, W007DPath.ZoomStops(1, 5));
        }

        [Test]
        public void StopIndexCyclesEveryStopSeconds()
        {
            Assert.AreEqual(0, W007DPath.StopIndex(0f, 3));
            Assert.AreEqual(0, W007DPath.StopIndex(9.99f, 3));
            Assert.AreEqual(1, W007DPath.StopIndex(10f, 3));
            Assert.AreEqual(2, W007DPath.StopIndex(25f, 3));
            Assert.AreEqual(0, W007DPath.StopIndex(30f, 3));
            Assert.AreEqual(0, W007DPath.StopIndex(55f, 1));
        }

        [Test]
        public void PanPathReturnsToItsStartAfterOneStop()
        {
            Assert.AreEqual(Vector2.zero, W007DPath.PanOffset(0f));
            Assert.Less(W007DPath.PanOffset(W007DPath.LegSeconds).y, 0f, "the first leg pans down");
            Assert.AreEqual(0f, W007DPath.PanOffset(2f * W007DPath.LegSeconds).magnitude, 0.001f, "down then up");
            Assert.Less(W007DPath.PanOffset(3f * W007DPath.LegSeconds).x, 0f, "the third leg pans left");
            Assert.AreEqual(0f, W007DPath.PanOffset(W007DPath.StopSeconds).magnitude, 0.001f, "the loop closes");
        }

        [Test]
        public void PanPathIsAPureFunctionOfTime()
        {
            for (var t = 0f; t <= W007DPath.StopSeconds; t += 0.37f)
            {
                Assert.AreEqual(W007DPath.PanOffset(t), W007DPath.PanOffset(t));
            }
        }

        [Test]
        public void StatsUseNearestRankPercentilesAndCountsAtLeast()
        {
            var stats = new W007DStats(200);
            for (var i = 0; i < 97; i++)
            {
                stats.Add(16.7f);
            }

            stats.Add(34f);
            stats.Add(51f);
            stats.Add(120f);
            Assert.AreEqual(100, stats.Count);
            Assert.AreEqual(16.7f, stats.Percentile(0.95f), 0.001f);
            Assert.AreEqual(51f, stats.Percentile(0.99f), 0.001f);
            Assert.AreEqual(120f, stats.Percentile(1f), 0.001f);
            Assert.AreEqual(3, stats.CountAtLeast(33f));
            Assert.AreEqual(2, stats.CountAtLeast(50f));
            Assert.AreEqual(120f, stats.Max(), 0.001f);
        }

        [Test]
        public void StatsDropSamplesPastCapacityAndResetClears()
        {
            var stats = new W007DStats(2);
            stats.Add(1f);
            stats.Add(2f);
            stats.Add(3f);
            Assert.AreEqual(2, stats.Count);
            Assert.AreEqual(1, stats.Dropped);
            stats.Reset();
            Assert.AreEqual(0, stats.Count);
            Assert.AreEqual(0, stats.Dropped);
            Assert.AreEqual(0f, stats.Percentile(0.5f));
        }
    }
}

using System;
using IdleFactory.DevTools.SpikeX3;
using IdleFactory.DevTools.SpikeX4;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools.X3
{
    /// <summary>F007-X5 animation CPU probe (SPIKE ONLY): the per-frame path allocates nothing, the report runs, and the command keys parse.</summary>
    [Category("AnimCpuProbe")]
    public sealed class AnimCpuProbeTests
    {
        private static void Frame(AnimCpuProbe p, int i)
        {
            p.PreControls();
            p.BeginStep();
            p.Acc1 += 10;
            p.Acc2 += 20;
            p.EndStep(i % 7 == 0 ? 1 : 0, 0, 3, 0);
            p.PostControls();
            p.Commit(i * 0.016f, i, 16.6f);
        }

        [Test]
        public void FramePathAllocatesNothing()
        {
            var p = new AnimCpuProbe(2, 3, 200, 2000, "a", "b", "c", "d");
            for (var i = 0; i < 50; i++)
            {
                Frame(p, i);   // warm-up: JIT and first-call costs
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 50; i < 1000; i++)
            {
                Frame(p, i);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0L), "PreControls/BeginStep/EndStep/PostControls/Commit must not allocate");
            Assert.That(p.Count, Is.EqualTo(1000));
        }

        [Test]
        public void ReportLogsStatsAndTail()
        {
            var p = new AnimCpuProbe(2, 2, 200, 2000, "a", "b", "c", "d");
            for (var i = 0; i < 400; i++)
            {
                Frame(p, i);
            }

            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe cfg level=2 controls=2"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=all n=400"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlEmptySw cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixSmall cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=a cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=b cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=c cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=d cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=other cond=all"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=posed0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=posed>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=event>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=gc>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=gc0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=prevSlow>25"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=nextSlow>25"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=swap>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=step cond=swap0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlEmptySw cond=posed>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlEmptySw cond=posed0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlEmptySw cond=gc>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlEmptySw cond=nextSlow>25"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixSmall cond=posed>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixSmall cond=posed0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixSmall cond=gc>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixSmall cond=nextSlow>25"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixLarge cond=posed>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixLarge cond=posed0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixLarge cond=gc>0"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe stat series=ctlFixLarge cond=nextSlow>25"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe tail p99="));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe tail-list"));
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("^T probe tail-gaps"));
            p.Report("T");
        }

        [Test]
        public void X4CommandKeysParse()
        {
            var c = new X4IsoConfig();
            Assert.That(c.Parse("probe", "2"), Is.True);
            Assert.That(c.Parse("probectl", "3"), Is.True);
            Assert.That(c.Parse("probefixsmall", "1000"), Is.True);
            Assert.That(c.Parse("probe", "5"), Is.False, "probe is 0..2");
            Assert.That(c.probe, Is.EqualTo(2));
            Assert.That(c.probectl, Is.EqualTo(3));
            Assert.That(c.ToString(), Does.Contain("probe=2 probectl=3"));
        }
    }
}

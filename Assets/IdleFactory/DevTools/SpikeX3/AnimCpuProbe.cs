using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Debug = UnityEngine.Debug;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>
    /// F007-X5 animation CPU investigation (SPIKE ONLY, DevTools): separates real animation cost from measurement artefacts. Allocation-free per frame:
    /// every buffer is allocated once in the constructor, and the object exists only when the command file asks for it (<c>probe=1|2</c>), so an ordinary run is unchanged.
    /// <list type="bullet">
    /// <item>Step total, timed with raw <see cref="Stopwatch.GetTimestamp"/> inside the driver's own <c>evalWatch</c> (the legacy <c>animEvalUs</c> stays comparable).</item>
    /// <item>Controls (<c>probectl</c>): 1 = empty Stopwatch Restart/Stop (the legacy method with nothing inside) and an empty raw timestamp pair; 2 = additionally two
    /// fixed deterministic loops (small about the Off cost, large about the Full cost) before the Step; 3 = the same loops after the Step (no warm-up effect on the Step).</item>
    /// <item>Phases (<c>probe</c> 1 = coarse, 2 = fine): P1..P4 are driver-defined (X3: state/event/advance, pose evaluation, transform writes, material swaps as a subset).</item>
    /// <item>Per sample: realtime, frame number, previous frame time, GC collection delta, slots posed, events running, writes, material swaps.</item>
    /// </list>
    /// </summary>
    public sealed class AnimCpuProbe
    {
        public const int MaxSamples = 40000;   // 600 s at 60 Hz plus headroom
        private const int MaxTail = 160;

        // series indices
        private const int SStep = 0, SEmptySw = 1, SEmptyRaw = 2, SFixSmall = 3, SFixLarge = 4, SP1 = 5, SP2 = 6, SP3 = 7, SP4 = 8, SOther = 9, SeriesCount = 10;

        public readonly int Level;      // 1 coarse phases, 2 fine phases
        public readonly int Controls;   // 0 none, 1 empty, 2 empty + fixed before, 3 empty + fixed after
        public readonly int FixedSmall, FixedLarge;

        /// <summary>Raw tick accumulators the instrumented code adds to between <see cref="BeginStep"/> and <see cref="EndStep"/>.</summary>
        public long Acc1, Acc2, Acc3, Acc4;

        private readonly string[] phaseNames;
        private readonly string[] seriesNames;
        private readonly float[][] series = new float[SeriesCount][];
        private readonly float[] at = new float[MaxSamples];
        private readonly float[] tMs = new float[MaxSamples];
        private readonly float[] dt = new float[MaxSamples];
        private readonly int[] frame = new int[MaxSamples];
        private readonly int[] gcDelta = new int[MaxSamples];
        private readonly int[] posed = new int[MaxSamples];
        private readonly int[] events = new int[MaxSamples];
        private readonly int[] writes = new int[MaxSamples];
        private readonly int[] swaps = new int[MaxSamples];
        private readonly float[] scratch = new float[MaxSamples];
        private readonly Stopwatch ctl = new Stopwatch();
        private readonly StringBuilder sb = new StringBuilder(4096);
        private readonly double tickUs;
        private int n;
        private bool pending, firstDone;
        private long t0Ticks, stepStart;
        private int lastGc, gcAtStart;
        private float sink;
        private float mulA = 0.9999f, addB = 0.0001f, seed = 0.5f;

        // pending (the last timed step, committed by Commit while the driver is sampling)
        private float pStep, pEmptySw, pEmptyRaw, pFixS, pFixL, pP1, pP2, pP3, pP4;
        private int pPosed, pEvents, pWrites, pSwaps;

        public int Count => n;

        public AnimCpuProbe(int level, int controls, int fixedSmall, int fixedLarge, string p1, string p2, string p3, string p4)
        {
            Level = Math.Max(1, Math.Min(2, level));
            Controls = Math.Max(0, Math.Min(3, controls));
            FixedSmall = Math.Max(1, fixedSmall);
            FixedLarge = Math.Max(1, fixedLarge);
            phaseNames = new[] { p1, p2, p3, p4 };
            seriesNames = new[] { "step", "ctlEmptySw", "ctlEmptyRaw", "ctlFixSmall", "ctlFixLarge", p1, p2, p3, p4, "other" };
            for (var i = 0; i < SeriesCount; i++)
            {
                series[i] = new float[MaxSamples];
            }

            tickUs = 1000000.0 / Stopwatch.Frequency;
        }

        // ------------------------------------------------------------------ timing (per frame, allocation-free)

        /// <summary>Controls that run before the timed step (empty Stopwatch, empty raw pair, and with controls=2 the fixed loops).</summary>
        public void PreControls()
        {
            pFixS = pFixL = 0f;
            if (Controls < 1)
            {
                return;
            }

            ctl.Restart();
            ctl.Stop();
            pEmptySw = (float)(ctl.Elapsed.TotalMilliseconds * 1000.0);
            var a = Stopwatch.GetTimestamp();
            var b = Stopwatch.GetTimestamp();
            pEmptyRaw = (float)((b - a) * tickUs);
            if (Controls == 2)
            {
                RunFixed();
            }
        }

        /// <summary>Controls that run after the timed step (controls=3).</summary>
        public void PostControls()
        {
            if (Controls == 3)
            {
                RunFixed();
            }
        }

        public void BeginStep()
        {
            Acc1 = Acc2 = Acc3 = Acc4 = 0;
            stepStart = Stopwatch.GetTimestamp();
        }

        public void EndStep(int slotsPosed, int eventsRunning, int poseWrites, int materialSwaps)
        {
            var end = Stopwatch.GetTimestamp();
            pStep = (float)((end - stepStart) * tickUs);
            pP1 = (float)(Acc1 * tickUs);
            pP2 = (float)(Acc2 * tickUs);
            pP3 = (float)(Acc3 * tickUs);
            pP4 = (float)(Acc4 * tickUs);
            pPosed = slotsPosed;
            pEvents = eventsRunning;
            pWrites = poseWrites;
            pSwaps = materialSwaps;
            pending = true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private float Work(int iterations)
        {
            var x = seed;
            var a = mulA;
            var b = addB;
            for (var i = 0; i < iterations; i++)
            {
                x = x * a + b;
            }

            return x;
        }

        private void RunFixed()
        {
            var a = Stopwatch.GetTimestamp();
            sink += Work(FixedSmall);
            var b = Stopwatch.GetTimestamp();
            sink += Work(FixedLarge);
            var c = Stopwatch.GetTimestamp();
            pFixS = (float)((b - a) * tickUs);
            pFixL = (float)((c - b) * tickUs);
        }

        /// <summary>Stores the pending step as one sample. Call from the driver's sampling path, only while sampling (the warm-up is not recorded).</summary>
        public void Commit(float now, int frameNumber, float frameDeltaMs)
        {
            if (!pending || n >= MaxSamples)
            {
                return;
            }

            pending = false;
            if (!firstDone)
            {
                firstDone = true;
                t0Ticks = stepStart;
                lastGc = GC.CollectionCount(0);
                gcAtStart = lastGc;
            }

            var i = n++;
            at[i] = now;
            tMs[i] = (float)((stepStart - t0Ticks) * tickUs / 1000.0);
            dt[i] = frameDeltaMs;
            frame[i] = frameNumber;
            var gc = GC.CollectionCount(0);
            gcDelta[i] = gc - lastGc;
            lastGc = gc;
            posed[i] = pPosed;
            events[i] = pEvents;
            writes[i] = pWrites;
            swaps[i] = pSwaps;
            series[SStep][i] = pStep;
            series[SEmptySw][i] = pEmptySw;
            series[SEmptyRaw][i] = pEmptyRaw;
            series[SFixSmall][i] = pFixS;
            series[SFixLarge][i] = pFixL;
            series[SP1][i] = pP1;
            series[SP2][i] = pP2;
            series[SP3][i] = pP3;
            series[SP4][i] = pP4;
            series[SOther][i] = pStep - pP1 - pP2 - pP3;   // loop overhead, env pose, puffs, timestamp cost; P4 is a subset of P2/P3 and not subtracted
        }

        // ------------------------------------------------------------------ report (once, after the run)

        // cond: 0 all, 1 no slot posed, 2 >=1 slot posed, 3 event running, 4 GC collection since previous sample, 5 no GC,
        // 6 previous frame slow (dt > 25 ms), 7 this frame turned slow (next dt > 25 ms), 8 material swap happened, 9 no material swap
        private bool Match(int i, int cond)
        {
            switch (cond)
            {
                case 0: return true;
                case 1: return posed[i] == 0;
                case 2: return posed[i] > 0;
                case 3: return events[i] > 0;
                case 4: return gcDelta[i] > 0;
                case 5: return gcDelta[i] == 0;
                case 6: return dt[i] > 25f;
                case 7: return i + 1 < n && dt[i + 1] > 25f;
                case 8: return swaps[i] > 0;
                default: return swaps[i] == 0;
            }
        }

        private static readonly string[] CondNames = { "all", "posed0", "posed>0", "event>0", "gc>0", "gc0", "prevSlow>25", "nextSlow>25", "swap>0", "swap0" };

        private void Flush()
        {
            Debug.Log(sb.ToString());
            sb.Length = 0;
        }

        private static float Pick(float[] sorted, int m, double q) => sorted[Math.Min(m - 1, Math.Max(0, (int)(q * m)))];

        private void StatLine(string tag, int s, int cond)
        {
            var ci = CultureInfo.InvariantCulture;
            var values = series[s];
            var m = 0;
            double sum = 0;
            for (var i = 0; i < n; i++)
            {
                if (Match(i, cond))
                {
                    scratch[m++] = values[i];
                    sum += values[i];
                }
            }

            sb.Length = 0;
            sb.Append(tag).Append(" probe stat series=").Append(seriesNames[s]).Append(" cond=").Append(CondNames[cond]).Append(" n=").Append(m);
            if (m > 0)
            {
                Array.Sort(scratch, 0, m);
                sb.Append(" mean=").Append((sum / m).ToString("F1", ci))
                    .Append(" p50=").Append(scratch[m / 2].ToString("F1", ci))
                    .Append(" p90=").Append(Pick(scratch, m, 0.90).ToString("F1", ci))
                    .Append(" p99=").Append(Pick(scratch, m, 0.99).ToString("F1", ci))
                    .Append(" p99.9=").Append(Pick(scratch, m, 0.999).ToString("F1", ci))
                    .Append(" max=").Append(scratch[m - 1].ToString("F1", ci));
            }

            Flush();
        }

        public void Report(string tag)
        {
            var ci = CultureInfo.InvariantCulture;
            sb.Length = 0;
            sb.Append(tag).Append(" probe cfg level=").Append(Level).Append(" controls=").Append(Controls)
                .Append(" fixSmall=").Append(FixedSmall).Append(" fixLarge=").Append(FixedLarge)
                .Append(" phases=").Append(phaseNames[0]).Append('|').Append(phaseNames[1]).Append('|').Append(phaseNames[2]).Append('|').Append(phaseNames[3])
                .Append(" stopwatchFrequency=").Append(Stopwatch.Frequency).Append(" highRes=").Append(Stopwatch.IsHighResolution)
                .Append(" tickUs=").Append(tickUs.ToString("0.#####", ci)).Append(" t0Ticks=").Append(t0Ticks)
                .Append(" samples=").Append(n).Append(" gcCollectionsInWindow=").Append(lastGc - gcAtStart)
                .Append(" sink=").Append(sink.ToString("F3", ci));
            Flush();
            if (n == 0)
            {
                return;
            }

            for (var s = 0; s < SeriesCount; s++)
            {
                if ((s == SEmptySw || s == SEmptyRaw) && Controls < 1 || (s == SFixSmall || s == SFixLarge) && Controls < 2 || s == SP4 && Level < 2 || s == SP3 && Level < 2)
                {
                    continue;
                }

                StatLine(tag, s, 0);
            }

            for (var c = 1; c < CondNames.Length; c++)
            {
                StatLine(tag, SStep, c);
            }

            if (Controls >= 1)
            {
                for (var k = 0; k < 3; k++)
                {
                    var s = k == 0 ? SEmptySw : k == 1 ? SFixSmall : SFixLarge;
                    if (s == SEmptySw || Controls >= 2)
                    {
                        StatLine(tag, s, 2);
                        StatLine(tag, s, 1);
                        StatLine(tag, s, 4);
                        StatLine(tag, s, 7);
                    }
                }
            }

            // composition of the slowest 1 % of steps: the single line that says whether the tail is state-change work or something else
            for (var i = 0; i < n; i++)
            {
                scratch[i] = series[SStep][i];
            }

            Array.Sort(scratch, 0, n);
            var p99 = Pick(scratch, n, 0.99);
            int tail = 0, tPosed = 0, tEvent = 0, tGc = 0, tPrevSlow = 0, tNextSlow = 0, tSwap = 0, tCtl = 0;
            for (var i = 0; i < n; i++)
            {
                if (series[SStep][i] < p99)
                {
                    continue;
                }

                tail++;
                tPosed += posed[i] > 0 ? 1 : 0;
                tEvent += events[i] > 0 ? 1 : 0;
                tGc += gcDelta[i] > 0 ? 1 : 0;
                tPrevSlow += dt[i] > 25f ? 1 : 0;
                tNextSlow += Match(i, 7) ? 1 : 0;
                tSwap += swaps[i] > 0 ? 1 : 0;
                tCtl += Controls >= 2 && series[SFixSmall][i] > 3f * FixedSmallMedian() ? 1 : 0;
            }

            sb.Length = 0;
            sb.Append(tag).Append(" probe tail p99=").Append(p99.ToString("F1", ci)).Append(" n=").Append(tail)
                .Append(" posed>0=").Append(tPosed).Append(" event>0=").Append(tEvent).Append(" swap>0=").Append(tSwap).Append(" gc>0=").Append(tGc)
                .Append(" prevSlow=").Append(tPrevSlow).Append(" nextSlow=").Append(tNextSlow).Append(" fixSmallAlsoSlow(>3x median)=").Append(tCtl);
            Flush();

            // the tail itself, in time order: i:frame:realtime:step/emptySw/fixS/fixL/P1/P2/P3/P4:posed:swaps:gc:dt, plus the frame gaps between tail samples
            var listed = 0;
            var prevFrame = -1;
            sb.Length = 0;
            var gaps = new StringBuilder();
            for (var i = 0; i < n && listed < MaxTail; i++)
            {
                if (series[SStep][i] < p99)
                {
                    continue;
                }

                if (sb.Length == 0)
                {
                    sb.Append(tag).Append(" probe tail-list (i:frame:realtime:step/emptySw/fixS/fixL/P1/P2/P3/P4:posed:swaps:gc:dt)");
                }

                sb.Append(' ').Append(i).Append(':').Append(frame[i]).Append(':').Append(at[i].ToString("F3", ci)).Append(':')
                    .Append(series[SStep][i].ToString("F0", ci)).Append('/').Append(series[SEmptySw][i].ToString("F1", ci)).Append('/')
                    .Append(series[SFixSmall][i].ToString("F0", ci)).Append('/').Append(series[SFixLarge][i].ToString("F0", ci)).Append('/')
                    .Append(series[SP1][i].ToString("F0", ci)).Append('/').Append(series[SP2][i].ToString("F0", ci)).Append('/')
                    .Append(series[SP3][i].ToString("F0", ci)).Append('/').Append(series[SP4][i].ToString("F0", ci)).Append(':')
                    .Append(posed[i]).Append(':').Append(swaps[i]).Append(':').Append(gcDelta[i]).Append(':').Append(dt[i].ToString("F1", ci));
                if (prevFrame >= 0)
                {
                    gaps.Append(' ').Append(frame[i] - prevFrame);
                }

                prevFrame = frame[i];
                listed++;
                if (sb.Length > 2800)
                {
                    Flush();
                }
            }

            if (sb.Length > 0)
            {
                Flush();
            }

            sb.Length = 0;
            sb.Append(tag).Append(" probe tail-gaps(frames)").Append(gaps.ToString());
            Flush();
        }

        private float FixedSmallMedian()
        {
            if (fixMedian > 0f)
            {
                return fixMedian;
            }

            var f = series[SFixSmall];
            for (var i = 0; i < n; i++)
            {
                scratch2[i] = f[i];
            }

            Array.Sort(scratch2, 0, n);
            fixMedian = Math.Max(0.001f, scratch2[n / 2]);
            return fixMedian;
        }

        private float fixMedian;
        private readonly float[] scratch2 = new float[MaxSamples];
    }
}

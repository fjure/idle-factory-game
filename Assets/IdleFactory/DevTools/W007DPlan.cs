using System;
using UnityEngine;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// The options of the W007-D performance driver (F007 T632), read from <c>w007d.txt</c> under the persistent data path (adb-pushable) or the <c>-w007d "k=v ..."</c> argument.
    /// Keys: <c>warmup</c> (s, default 30), <c>window</c> (s, default 60), <c>windows</c> (count, default 1), <c>quit</c> (0/1), <c>overlay</c> (off hides the DevTools overlay, default off).
    /// </summary>
    public sealed class W007DOptions
    {
        public const string FileName = "w007d.txt";
        public const string Argument = "-w007d";

        public float WarmupSeconds { get; private set; } = 30f;

        public float WindowSeconds { get; private set; } = 60f;

        public int Windows { get; private set; } = 1;

        public bool QuitAtEnd { get; private set; }

        public bool HideOverlay { get; private set; } = true;

        /// <summary>False (<c>cam=0</c>) leaves the camera untouched, to attribute per-frame allocation to the camera path.</summary>
        public bool DriveCamera { get; private set; } = true;

        /// <summary>False (<c>gpu=0</c>) skips the frame-timing capture, to attribute per-frame allocation to the driver's own sampling.</summary>
        public bool CaptureTimings { get; private set; } = true;

        /// <summary>T664: a non-empty <c>prof=&lt;file&gt;</c> records a binary profiler log of the sample window to that file (allocation attribution). Empty (default) records nothing.</summary>
        public string ProfilerLogPath { get; private set; } = string.Empty;

        /// <summary>
        /// T685: a comma-separated <c>variants=</c> list, one entry per window in turn, to find what costs GPU time inside one session: <c>all</c> draws everything, <c>-Name</c> leaves out every renderer whose
        /// shader name ends with that name (for example <c>-Vapour</c>), <c>-@Name</c> every renderer on that sorting layer or whose object name starts with it, <c>far</c> draws every machine with its far model. Empty (default) changes nothing.
        /// </summary>
        public string[] Variants { get; private set; } = Array.Empty<string>();

        /// <summary>Parses <c>key=value</c> tokens separated by whitespace; unknown keys and malformed values keep the default.</summary>
        public static W007DOptions Parse(string text)
        {
            var options = new W007DOptions();
            if (string.IsNullOrWhiteSpace(text))
            {
                return options;
            }

            foreach (var token in text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = token.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                var key = token.Substring(0, eq).Trim().ToLowerInvariant();
                var value = token.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "warmup":
                        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var warm) && warm >= 0f)
                        {
                            options.WarmupSeconds = warm;
                        }

                        break;
                    case "window":
                        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var win) && win >= 1f)
                        {
                            options.WindowSeconds = win;
                        }

                        break;
                    case "windows":
                        if (int.TryParse(value, out var count) && count >= 1)
                        {
                            options.Windows = count;
                        }

                        break;
                    case "quit":
                        options.QuitAtEnd = value == "1";
                        break;
                    case "prof":
                        options.ProfilerLogPath = value;
                        break;
                    case "variants":
                        options.Variants = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        break;
                    case "cam":
                        options.DriveCamera = value != "0";
                        break;
                    case "gpu":
                        options.CaptureTimings = value != "0";
                        break;
                    case "overlay":
                        options.HideOverlay = !string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
                        break;
                }
            }

            return options;
        }

        /// <summary>The options text from the command line (the token after <see cref="Argument"/>), else the options file, else null (the driver stays off).</summary>
        public static string Locate(string[] commandLine, string persistentDataPath)
        {
            if (commandLine != null)
            {
                var index = Array.IndexOf(commandLine, Argument);
                if (index >= 0)
                {
                    return index + 1 < commandLine.Length ? commandLine[index + 1] : string.Empty;
                }
            }

            try
            {
                var path = System.IO.Path.Combine(persistentDataPath ?? string.Empty, FileName);
                if (System.IO.File.Exists(path))
                {
                    return System.IO.File.ReadAllText(path);
                }
            }
            catch (Exception)
            {
                // No options file readable: the driver stays off.
            }

            return null;
        }
    }

    /// <summary>
    /// The fixed camera path of W007-D: the loop is <see cref="StopSeconds"/> at each zoom stop in turn (lowest level, middle, highest), and inside a stop the camera pans down, up, left and
    /// right in four equal legs, ending where it started. The pan offset is a pure function of the time in the stop, so the path does not depend on the frame rate.
    /// </summary>
    public static class W007DPath
    {
        public const float StopSeconds = 10f;
        public const float LegSeconds = StopSeconds / 4f;
        public const float PanSpeedPixelsPerSecond = 160f;

        /// <summary>Distinct integer zoom stops between the bounds: the lowest, the middle and the highest level (one stop when the range has one level).</summary>
        public static int[] ZoomStops(int lowerBound, int upperBound)
        {
            if (upperBound <= lowerBound)
            {
                return new[] { lowerBound };
            }

            var middle = lowerBound + (upperBound - lowerBound) / 2;
            return middle == lowerBound || middle == upperBound ? new[] { lowerBound, upperBound } : new[] { lowerBound, middle, upperBound };
        }

        /// <summary>
        /// T659: the zoom stops of a camera model under either policy: the whole levels of the integer policy as before, or under the continuous policy the whole-loop fit, the middle and the
        /// capped maximum (one stop when the range is a single level).
        /// </summary>
        public static float[] ZoomStopsFor(IdleFactory.Unity.Presentation.CameraScaleModel model)
        {
            if (!model.IsContinuous)
            {
                var whole = ZoomStops(model.LowerBound, model.UpperBound);
                var converted = new float[whole.Length];
                for (var i = 0; i < whole.Length; i++)
                {
                    converted[i] = whole[i];
                }

                return converted;
            }

            if (model.IsSingleLevel)
            {
                return new[] { model.MinZoom };
            }

            return new[] { model.MinZoom, (model.MinZoom + model.MaxZoom) * 0.5f, model.MaxZoom };
        }

        /// <summary>
        /// One zoom-button step of <paramref name="controller"/> toward <paramref name="target"/>. False when the zoom is at the target (within 0.01) or one more step would not get closer
        /// (a continuous step is a factor, so it need not land on the target; an overshooting step is undone).
        /// </summary>
        public static bool StepToward(IdleFactory.Unity.Presentation.FactoryCameraController controller, float target)
        {
            var zoom = controller.ZoomScale;
            if (Mathf.Abs(zoom - target) <= 0.01f)
            {
                return false;
            }

            var direction = zoom < target ? 1 : -1;
            controller.ZoomFromVisibleControl(direction);
            if (Mathf.Abs(controller.ZoomScale - target) >= Mathf.Abs(zoom - target))
            {
                controller.ZoomFromVisibleControl(-direction);
                return false;
            }

            return true;
        }

        /// <summary>The index of the zoom stop at <paramref name="seconds"/> of the loop.</summary>
        public static int StopIndex(float seconds, int stopCount)
        {
            if (stopCount <= 1 || seconds < 0f)
            {
                return 0;
            }

            return (int)(seconds / StopSeconds) % stopCount;
        }

        /// <summary>The screen-pixel pan offset from the stop's start at <paramref name="secondsInStop"/> (0 to <see cref="StopSeconds"/>).</summary>
        public static Vector2 PanOffset(float secondsInStop)
        {
            var t = Mathf.Clamp(secondsInStop, 0f, StopSeconds);
            var leg = Mathf.Min((int)(t / LegSeconds), 3);
            var into = t - leg * LegSeconds;
            var distance = PanSpeedPixelsPerSecond * LegSeconds;
            Vector2 start;
            Vector2 direction;
            switch (leg)
            {
                case 0:
                    start = Vector2.zero;
                    direction = new Vector2(0f, -1f);
                    break;
                case 1:
                    start = new Vector2(0f, -distance);
                    direction = new Vector2(0f, 1f);
                    break;
                case 2:
                    start = Vector2.zero;
                    direction = new Vector2(-1f, 0f);
                    break;
                default:
                    start = new Vector2(-distance, 0f);
                    direction = new Vector2(1f, 0f);
                    break;
            }

            return start + direction * (PanSpeedPixelsPerSecond * into);
        }
    }

    /// <summary>Frame-interval statistics of one sampling window, without per-frame allocation after construction (the buffer is fixed).</summary>
    public sealed class W007DStats
    {
        private readonly float[] intervalsMs;
        private int count;

        public W007DStats(int capacity)
        {
            intervalsMs = new float[Math.Max(1, capacity)];
        }

        public int Count => count;

        public int Dropped { get; private set; }

        public void Reset()
        {
            count = 0;
            Dropped = 0;
        }

        public void Add(float intervalMilliseconds)
        {
            if (count < intervalsMs.Length)
            {
                intervalsMs[count++] = intervalMilliseconds;
            }
            else
            {
                Dropped++;
            }
        }

        /// <summary>Nearest-rank percentile (0 to 1) of the stored intervals; 0 with no samples. Sorts a copy, so call it once per window, not per frame.</summary>
        public float Percentile(float fraction)
        {
            if (count == 0)
            {
                return 0f;
            }

            var copy = new float[count];
            Array.Copy(intervalsMs, copy, count);
            Array.Sort(copy);
            var rank = Mathf.Clamp(Mathf.CeilToInt(count * Mathf.Clamp01(fraction)), 1, count);
            return copy[rank - 1];
        }

        public int CountAtLeast(float milliseconds)
        {
            var n = 0;
            for (var i = 0; i < count; i++)
            {
                if (intervalsMs[i] >= milliseconds)
                {
                    n++;
                }
            }

            return n;
        }

        public float Max()
        {
            var max = 0f;
            for (var i = 0; i < count; i++)
            {
                max = Mathf.Max(max, intervalsMs[i]);
            }

            return max;
        }

        public float Mean()
        {
            if (count == 0)
            {
                return 0f;
            }

            double sum = 0;
            for (var i = 0; i < count; i++)
            {
                sum += intervalsMs[i];
            }

            return (float)(sum / count);
        }
    }
}

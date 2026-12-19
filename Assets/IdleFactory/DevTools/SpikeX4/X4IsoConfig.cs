using System;
using System.Globalization;
using System.Text;

namespace IdleFactory.DevTools.SpikeX4
{
    /// <summary>
    /// F007-X5 rendering-cost isolation (SPIKE ONLY, DevTools): every knob one APK can switch at start-up from <c>files/x4slice-cmd.txt</c> (one <c>key=value</c> per line).
    /// The defaults are the 2026-12-18 "x4-as-measured" Soft configuration (2 machines, main-light soft shadows 2048 / 56 m / one cascade, three per-pixel pendant
    /// lights, full soft shader, LOD auto, MSAA off, HDR off, render scale 1), so an empty command file reproduces that run.
    /// </summary>
    public sealed class X4IsoConfig
    {
        public enum ShadowMode { Off = 0, Hard = 1, Soft = 2 }
        public enum CasterSet { All = 0, Machines = 1, None = 2 }
        public enum LightMode { Off = 0, PerVertex = 1, PerPixel = 2 }
        public enum MaterialSet { Full = 0, Simple = 1, Unlit = 2, Baked = 3, BakedToon = 4 }
        public enum LightSource { Real = 0, Baked = 1 }
        public enum ContactMode { None = 0, Blob = 1 }
        public enum AnimMode { Full = 0, Reduced = 1, Off = 2 }

        public string name = "";
        public int style = 1;
        public X4SliceDriver.Compare compare = X4SliceDriver.Compare.X4;
        public bool closeUp;
        public float warmup = -1f;
        public float sample = 30f;
        public ShadowMode shadows = ShadowMode.Soft;
        public int shadowRes = 2048;
        public float shadowDist = 56f;
        public bool shadowFit;
        public CasterSet casters = CasterSet.All;
        public int addLights = 3;
        public LightMode addLightMode = LightMode.PerPixel;
        public LightSource lights = LightSource.Real;
        public const int MaxPools = 8;
        public int pools = 3;
        public float poolGain = 1f;
        public float topLight = 0.30f;
        public ContactMode contact;
        public bool stills;
        public bool normal = true;
        public bool orm = true;
        public int lod = -1;                 // -1 auto (LODGroup), 0 force LOD0, 1 force LOD1
        public MaterialSet mat = MaterialSet.Full;
        public int machines = 2;             // 1..12; layouts exist for 2, 6 and 12 (see X4SliceDriver)
        public AnimMode anim = AnimMode.Full;
        public int msaa = 1;
        public bool hdr;
        public float renderScale = 1f;
        public int probe;                    // X5 animation CPU probe: 0 off, 1 total + phases, 2 per-mover-kind phases (see SpikeX3.AnimCpuProbe)
        public int probectl;                 // 0 none, 1 empty-stopwatch control, 2 + fixed loops before, 3 + fixed loops after the timed animation
        public int probefixsmall = 4000;
        public int probefixlarge = 80000;
        public bool skipFtm;                 // R04 GC isolation: skip FrameTimingManager.CaptureFrameTimings() per frame

        /// <summary>Unknown keys and unparsable values of the last <see cref="Parse"/> calls, one per line (empty when clean).</summary>
        public string errors = "";

        private static bool Float(string v, out float f) => float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

        private static bool OnOff(string v, out bool on)
        {
            on = v == "on" || v == "1" || v == "true";
            return on || v == "off" || v == "0" || v == "false";
        }

        /// <summary>Applies one command line entry; returns false (and records the reason in <see cref="errors"/>) for an unknown key or bad value.</summary>
        public bool Parse(string key, string value)
        {
            var ok = true;
            float f;
            bool b;
            switch (key)
            {
                case "name": name = value; break;
                case "style": style = Math.Max(0, Array.IndexOf(X4SliceDriver.StyleNames, value)); break;
                case "compare": compare = value == "x3" ? X4SliceDriver.Compare.X3 : value == "side" ? X4SliceDriver.Compare.SideBySide : X4SliceDriver.Compare.X4; break;
                case "camera": closeUp = value == "close"; break;
                case "warmup": ok = Float(value, out warmup); break;
                case "sample": ok = Float(value, out sample); break;
                case "shadows": ok = value == "off" || value == "hard" || value == "soft"; shadows = value == "off" ? ShadowMode.Off : value == "hard" ? ShadowMode.Hard : ShadowMode.Soft; break;
                case "shadowres": ok = Float(value, out f) && (int)f >= 128 && (int)f <= 4096; if (ok) shadowRes = (int)f; break;
                case "shadowdist": ok = Float(value, out f) && f > 0f; if (ok) shadowDist = f; break;
                case "shadowfit": ok = value == "0" || value == "1"; if (ok) shadowFit = value == "1"; break;
                case "casters": ok = value == "all" || value == "machines" || value == "none"; casters = value == "machines" ? CasterSet.Machines : value == "none" ? CasterSet.None : CasterSet.All; break;
                case "addlights": ok = Float(value, out f) && f >= 0f; if (ok) addLights = (int)f; break;
                case "addlightmode": ok = value == "perpixel" || value == "pervertex" || value == "off"; addLightMode = value == "pervertex" ? LightMode.PerVertex : value == "off" ? LightMode.Off : LightMode.PerPixel; break;
                case "lights": ok = value == "real" || value == "baked"; if (ok) lights = value == "baked" ? LightSource.Baked : LightSource.Real; break;
                case "pools": ok = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 0 && count <= MaxPools; if (ok) pools = count; break;
                case "poolgain": ok = Float(value, out f) && f >= 0f && !float.IsInfinity(f); if (ok) poolGain = f; break;
                case "toplight": ok = Float(value, out f) && f >= 0f && !float.IsInfinity(f); if (ok) topLight = f; break;
                case "contact": ok = value == "none" || value == "blob"; if (ok) contact = value == "blob" ? ContactMode.Blob : ContactMode.None; break;
                case "stills": ok = OnOff(value, out b); if (ok) stills = b; break;
                case "normal": ok = OnOff(value, out b); normal = b; break;
                case "orm": ok = OnOff(value, out b); orm = b; break;
                case "lod": ok = value == "auto" || value == "0" || value == "1"; lod = value == "0" ? 0 : value == "1" ? 1 : -1; break;
                case "mat":
                    switch (value)
                    {
                        case "full": mat = MaterialSet.Full; break;
                        case "simple": mat = MaterialSet.Simple; break;
                        case "unlit": mat = MaterialSet.Unlit; break;
                        case "baked": mat = MaterialSet.Baked; break;
                        case "bakedtoon": mat = MaterialSet.BakedToon; break;
                        default: ok = false; break;
                    }
                    break;
                case "machines": ok = Float(value, out f) && f >= 1f && f <= X4SliceDriver.MaxMachines; if (ok) machines = (int)f; break;
                case "anim": ok = value == "full" || value == "reduced" || value == "off"; anim = value == "reduced" ? AnimMode.Reduced : value == "off" ? AnimMode.Off : AnimMode.Full; break;
                case "msaa": ok = Float(value, out f) && (f == 1f || f == 2f || f == 4f || f == 8f); if (ok) msaa = (int)f; break;
                case "hdr": ok = OnOff(value, out b); hdr = b; break;
                case "probe": ok = Float(value, out f) && f >= 0f && f <= 2f; if (ok) probe = (int)f; break;
                case "probectl": ok = Float(value, out f) && f >= 0f && f <= 3f; if (ok) probectl = (int)f; break;
                case "probefixsmall": ok = Float(value, out f) && f >= 1f; if (ok) probefixsmall = (int)f; break;
                case "probefixlarge": ok = Float(value, out f) && f >= 1f; if (ok) probefixlarge = (int)f; break;
                case "skipftm": ok = OnOff(value, out b); if (ok) skipFtm = b; break;
                case "renderscale": ok = Float(value, out f) && f >= 0.1f && f <= 2f; if (ok) renderScale = f; break;
                default:
                    errors += "unknown key '" + key + "'; ";
                    return false;
            }

            if (!ok)
            {
                errors += "bad value '" + value + "' for '" + key + "'; ";
            }

            return ok;
        }

        public override string ToString()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(256);
            sb.Append("name=").Append(name.Length == 0 ? "-" : name)
                .Append(" style=").Append(X4SliceDriver.StyleNames[style])
                .Append(" compare=").Append(compare).Append(" camera=").Append(closeUp ? "close" : "phone")
                .Append(" shadows=").Append(shadows.ToString().ToLowerInvariant())
                .Append(" shadowres=").Append(shadowRes).Append(" shadowdist=").Append(shadowDist.ToString("0.#", ci))
                .Append(" shadowfit=").Append(shadowFit ? '1' : '0')
                .Append(" casters=").Append(casters.ToString().ToLowerInvariant())
                .Append(" addlights=").Append(addLights).Append(" addlightmode=").Append(addLightMode.ToString().ToLowerInvariant())
                .Append(" lights=").Append(lights.ToString().ToLowerInvariant()).Append(" pools=").Append(pools)
                .Append(" poolgain=").Append(poolGain.ToString("0.###", ci)).Append(" toplight=").Append(topLight.ToString("0.###", ci))
                .Append(" contact=").Append(contact.ToString().ToLowerInvariant()).Append(" stills=").Append(stills ? "on" : "off")
                .Append(" normal=").Append(normal ? "on" : "off").Append(" orm=").Append(orm ? "on" : "off")
                .Append(" lod=").Append(lod < 0 ? "auto" : lod.ToString(ci))
                .Append(" mat=").Append(mat.ToString().ToLowerInvariant())
                .Append(" machines=").Append(machines)
                .Append(" anim=").Append(anim.ToString().ToLowerInvariant())
                .Append(" msaa=").Append(msaa).Append(" hdr=").Append(hdr ? "on" : "off").Append(" renderscale=").Append(renderScale.ToString("0.##", ci))
                .Append(" probe=").Append(probe).Append(" probectl=").Append(probectl)
                .Append(" skipftm=").Append(skipFtm ? '1' : '0')
                .Append(" warmup=").Append(warmup.ToString("0.#", ci)).Append(" sample=").Append(sample.ToString("0.#", ci));
            return sb.ToString();
        }
    }
}

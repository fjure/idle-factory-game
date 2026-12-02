using System;
using IdleFactory.Unity.Presentation;
using UnityEngine;

namespace IdleFactory.Editor.Art
{
    /// <summary>
    /// The layered layouts of the first machines (F007 T647), read from the pipeline manifests so that no number is typed twice: direction B from
    /// <c>art-source/f007/prototype/B/miner/manifest.json</c> (the overlay offset in the base canvas, the shadow multiply tint and strength cap), direction A as a single-key machine
    /// (its one animated Miner key). The showcase scene builder serializes them; the tests compare the view against the same manifest fields.
    /// </summary>
    public static class F007FirstMachineLayouts
    {
        /// <summary>Direction B: base, 14-frame overlay at the manifest rate, half-resolution emissive and shadow.</summary>
        public static LayeredMachineLayout LayoutForB()
        {
            var manifest = F007BArtIntegration.ReadManifest();
            var overlay = F007BArtIntegration.EntryOf(manifest, "overlay");
            var shadow = F007BArtIntegration.EntryOf(manifest, "shadow");
            var tint = shadow.multiplyTint ?? throw new InvalidOperationException("The shadow layer of the B manifest has no multiplyTint.");
            var offset = overlay.offsetInBaseCanvasPx ?? throw new InvalidOperationException("The overlay layer of the B manifest has no offsetInBaseCanvasPx.");
            return new LayeredMachineLayout(
                "miner",
                F007BArtIntegration.EntryOf(manifest, "base").key,
                overlay.key,
                F007BArtIntegration.EntryOf(manifest, "emissive").key,
                shadow.key,
                new Vector2Int(offset[0], offset[1]),
                new Color32((byte)tint[0], (byte)tint[1], (byte)tint[2], 255),
                shadow.shadowStrengthCap);
        }

        /// <summary>Direction A: a single-key machine (the animated Miner key); it has no further layer.</summary>
        public static LayeredMachineLayout LayoutForA() => LayeredMachineLayout.SingleKey("miner", F007AArtIntegration.MinerKey);

        /// <summary>Direction A, any other machine of the F007-A profile (T618): a single-key layout over one catalog key (Smelter, Press, Assembler, a stage or tier of the Miner, a Depot state).</summary>
        public static LayeredMachineLayout LayoutForAKey(string machineId, string key) => LayeredMachineLayout.SingleKey(machineId, key);
    }
}

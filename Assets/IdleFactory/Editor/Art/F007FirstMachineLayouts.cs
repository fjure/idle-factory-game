using System;
using System.Linq;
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

        /// <summary>
        /// Direction B, a machine of the F007-B profile (T622: <c>smelter</c>, <c>press</c>, <c>assembler</c>, or the Miner at <c>miner-s1</c> / <c>miner-t1</c>): its base key, its 14-frame overlay,
        /// its half-resolution emissive and shadow layers, all read from the pipeline manifests. The stage and tier variants are base layers on the Miner canvas and share the Miner's other layers.
        /// </summary>
        public static LayeredMachineLayout LayoutForBMachine(string sourceDir)
        {
            var family = F007BArtIntegration.FamilyOf(sourceDir);
            var layers = sourceDir.StartsWith("miner-", StringComparison.Ordinal) ? F007BArtIntegration.Families[0] : family;
            var baseKey = F007BArtIntegration.EntryOf(F007BArtIntegration.ReadManifest(family), "base").key;
            return Compose(sourceDir, baseKey, F007BArtIntegration.ReadManifest(layers), "overlay");
        }

        /// <summary>Direction B, the Depot in one fill state (<c>EMPTY</c>, <c>LOW</c>, <c>HIGH</c>, <c>FULL</c>): the body with its window empty plus, for the three filled states, the fill still.</summary>
        public static LayeredMachineLayout LayoutForBDepot(string fill)
        {
            var manifest = F007BArtIntegration.ReadManifest(F007BArtIntegration.FamilyOf("depot"));
            var baseKey = F007BArtIntegration.EntryOf(manifest, "base").key;
            return Compose("depot-" + fill.ToLowerInvariant(), baseKey, manifest, "fill", fill == "EMPTY" ? null : "F007-B-DEPOT-FILL-" + fill);
        }

        private static LayeredMachineLayout Compose(string machineId, string baseKey, F007BArtIntegration.LayerManifest manifest, string overlayLayer, string overlayKey = null)
        {
            var shadow = F007BArtIntegration.EntryOf(manifest, "shadow");
            var tint = shadow.multiplyTint ?? throw new InvalidOperationException("The shadow layer of " + machineId + " has no multiplyTint.");
            var overlay = manifest.entries.FirstOrDefault(e => e.layer == overlayLayer && (overlayKey == null ? overlayLayer == "overlay" : e.key == overlayKey));
            var offset = overlay != null ? overlay.offsetInBaseCanvasPx : new[] { 0, 0 };
            return new LayeredMachineLayout(
                machineId,
                baseKey,
                overlay != null ? overlay.key : string.Empty,
                F007BArtIntegration.EntryOf(manifest, "emissive").key,
                shadow.key,
                new Vector2Int(offset[0], offset[1]),
                new Color32((byte)tint[0], (byte)tint[1], (byte)tint[2], 255),
                shadow.shadowStrengthCap);
        }
    }
}

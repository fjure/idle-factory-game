using System;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation;
using UnityEngine;

namespace IdleFactory.DevTools.SpikeX3
{
    // F007-X3.1 Unity vertical slice (SPIKE ONLY, DevTools): the presentation rules of the slice, free of scene state so Edit Mode-style tests can pin them.
    // None of these rules decides gameplay: they map Core read models (levels, prestige count, machine views, slot snapshots) to what is shown and where.

    /// <summary>The prestige-era axis (X3-01): unlimited prestige cycles, the visual era caps at the last look.</summary>
    public static class X3Era
    {
        public const int Count = 4;
        public static readonly string[] Names = { "Mechanisch", "Elektrifiziert", "Automatisiert", "Präzision" };

        /// <summary>The visual era of a prestige count: min(count, 3). Any count is valid; only the look stops changing.</summary>
        public static int Of(long prestigeCount) => prestigeCount <= 0 ? 0 : prestigeCount >= Count - 1 ? Count - 1 : (int)prestigeCount;

        /// <summary>True when more prestige cycles no longer change the look (the counter keeps counting, prestige is never blocked by the era).</summary>
        public static bool IsLastLook(long prestigeCount) => Of(prestigeCount) == Count - 1;
    }

    /// <summary>The machine build-stage axis (X3-07): the geometry changes at the Core milestone levels 10, 25, 50 and 100.</summary>
    public static class X3Stage
    {
        public const int Count = 5;
        public static readonly int[] FromLevel = { 1, 10, 25, 50, 100 };

        // the D2 variant children of every machine FBX (D2SpikeBuilder.MachineVariants): S0_T1, S1_T1, S2_T1, S3_T1, S3_T0, S3_T2, S3_T3
        private static readonly int[] StageThreeByEra = { 4, 3, 5, 6 };

        public static int OfLevel(int level)
        {
            var s = 0;
            for (var i = 1; i < FromLevel.Length; i++)
            {
                if (level >= FromLevel[i])
                {
                    s = i;
                }
            }

            return s;
        }

        /// <summary>The level at which the next stage starts, or 0 at the last stage.</summary>
        public static int NextStageLevel(int level)
        {
            var s = OfLevel(level);
            return s + 1 < FromLevel.Length ? FromLevel[s + 1] : 0;
        }

        /// <summary>The D2 variant child to show: stages 0-2 are S0..S2 (finish T1); stage 3 and 4 use the S3 finish of the era (T0..T3). Stage 4 adds the Lv 100 crown (a separate part).</summary>
        public static int VariantIndex(int stage, int era)
        {
            if (stage < 3)
            {
                return Mathf.Max(0, stage);
            }

            return StageThreeByEra[Mathf.Clamp(era, 0, X3Era.Count - 1)];
        }

        public static bool HasCrown(int stage) => stage >= 4;
    }

    /// <summary>What a slot shows (X3-02): a machine only when Core reports the slot occupied, in its real stage; an empty slot shows the free marking, a locked slot the locked marking.</summary>
    public enum X3SlotLook
    {
        Hidden = 0,
        Free = 1,
        Machine = 2,
        Locked = 3,
    }

    public static class X3SlotRule
    {
        public static X3SlotLook LookOf(SlotStatus status) => status == SlotStatus.Occupied ? X3SlotLook.Machine : status == SlotStatus.Empty ? X3SlotLook.Free : X3SlotLook.Locked;

        /// <summary>Locked slots are drawn only for the next hall level (the expansion preview); anything beyond is not drawn.</summary>
        public static X3SlotLook LookOf(SlotStatus status, int unlocksAtFactoryLevel, int factoryLevel)
        {
            if (status == SlotStatus.Locked && unlocksAtFactoryLevel > factoryLevel + 1)
            {
                return X3SlotLook.Hidden;
            }

            return LookOf(status);
        }
    }

    /// <summary>The presented machine state (X3-08): recomputed from Core's machine view every tick through the game's own precedence (<see cref="SlotGridModel.StateFor"/>).</summary>
    public static class X3StateMap
    {
        // the animation definition's state binding ids (d2-animation-proposal.md section 2.3), indexed by MachineVisualState
        public static readonly string[] AnimStateId = { "running", "blocked", "missingInput", "storageFull", "idle", "disabled" };
        public static readonly string[] Label = { "läuft", "fertig, wartet", "Material fehlt", "Lager voll", "ohne Arbeit", "ausgeschaltet" };

        public static MachineVisualState Of(in MachineStateView view) => SlotGridModel.StateFor(view.IsActive, view.Blocker, view.Phase);

        public static MachineVisualState Of(bool isActive, MachineBlocker blocker, MachinePhase phase) => SlotGridModel.StateFor(isActive, blocker, phase);

        public static string AnimState(MachineVisualState state) => AnimStateId[(int)state];
    }

    /// <summary>One machine hit target in panel points (y down).</summary>
    public struct X3HitTarget
    {
        public int Slot;
        public Rect Visual;   // the projected machine bounds
        public Rect Hit;      // the enlarged, invisible hit box
        public Vector2 Centre => Visual.center;
    }

    /// <summary>X3-03: every machine hit box is at least 44 x 44 pt; an ambiguous tap goes to the nearest visual centre.</summary>
    public static class X3HitTargets
    {
        public const float MinPoints = 44f;

        public static Rect Enlarge(Rect visual, float min = MinPoints)
        {
            var w = Mathf.Max(min, visual.width);
            var h = Mathf.Max(min, visual.height);
            return new Rect(visual.center.x - w * 0.5f, visual.center.y - h * 0.5f, w, h);
        }

        /// <summary>Fills <see cref="X3HitTarget.Hit"/> for the first <paramref name="count"/> targets.</summary>
        public static void Resolve(X3HitTarget[] targets, int count, float min = MinPoints)
        {
            for (var i = 0; i < count; i++)
            {
                targets[i].Hit = Enlarge(targets[i].Visual, min);
            }
        }

        /// <summary>The slot whose hit box contains the point; among several, the nearest visual centre (overlaps resolved). -1 for none. Allocation-free.</summary>
        public static int Pick(X3HitTarget[] targets, int count, Vector2 point)
        {
            var best = -1;
            var bestD = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                if (!targets[i].Hit.Contains(point))
                {
                    continue;
                }

                var d = (targets[i].Centre - point).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = targets[i].Slot;
                }
            }

            return best;
        }
    }

    public enum X3DockSide
    {
        Bottom = 0,
        Top = 1,
    }

    /// <summary>X3-04: the dock opens on the side away from the selected machine and asks for a camera scroll when the selection would still be covered.</summary>
    public static class X3DockPlacement
    {
        public const float Margin = 8f;

        /// <summary>Bottom when the selection sits in the upper half of the free area, otherwise top (panel points, y down).</summary>
        public static X3DockSide SideFor(Rect selection, float screenHeight, float safeTop, float safeBottom)
        {
            var mid = safeTop + (screenHeight - safeTop - safeBottom) * 0.5f;
            return selection.center.y <= mid ? X3DockSide.Bottom : X3DockSide.Top;
        }

        /// <summary>The dock rectangle for a side (full width).</summary>
        public static Rect DockRect(X3DockSide side, float screenWidth, float screenHeight, float dockHeight, float safeTop, float safeBottom, float topBar = 0f)
            => side == X3DockSide.Bottom ? new Rect(0f, screenHeight - safeBottom - dockHeight, screenWidth, dockHeight) : new Rect(0f, safeTop + topBar, screenWidth, dockHeight);

        /// <summary>
        /// The vertical screen shift (points, positive = move the world down on screen) that keeps the selection inside the free area between the dock and the
        /// opposite edge (with <see cref="Margin"/>); 0 when it is already clear. The free area is clipped by <paramref name="topBar"/> (the HUD strip at the top).
        /// </summary>
        public static float ScrollToClear(Rect selection, X3DockSide side, float screenHeight, float dockHeight, float safeTop, float safeBottom, float topBar)
        {
            // a top dock sits below the HUD strip (the driver places it at safeTop + topBar), so the two stack; at 200 % text the strip is tall
            var freeTop = side == X3DockSide.Top ? safeTop + topBar + dockHeight : safeTop + topBar;
            var freeBottom = side == X3DockSide.Bottom ? screenHeight - safeBottom - dockHeight : screenHeight - safeBottom;
            freeTop += Margin;
            freeBottom -= Margin;
            if (selection.height > freeBottom - freeTop)
            {
                // taller than the free area: centre it there
                return (freeTop + freeBottom) * 0.5f - selection.center.y;
            }

            if (selection.yMin < freeTop)
            {
                return freeTop - selection.yMin;
            }

            if (selection.yMax > freeBottom)
            {
                return freeBottom - selection.yMax;
            }

            return 0f;
        }
    }

    /// <summary>The quantity step of the dock (X3-05).</summary>
    public enum X3BuyStep
    {
        One = 0,
        Ten = 1,
        TwentyFive = 2,
        Max = 3,
    }

    /// <summary>
    /// X3-05, one purchase model for tap, hold and keyboard: a tap (press and release on the button before the hold delay) buys one step of the selected quantity;
    /// holding past the delay buys one step at the delay and then one step per repeat interval; release ends the hold without an extra purchase; leaving the button,
    /// Escape or losing focus cancels a pending tap without buying and stops the repeat. Enter or Space buys exactly one step. The model only counts steps; the
    /// purchase itself is a Core command per level.
    /// </summary>
    public sealed class X3BuyHold
    {
        public const float HoldDelay = 0.45f;
        public const float RepeatInterval = 0.18f;

        private bool pressed;
        private bool holding;
        private float pressTime;
        private float nextRepeat;

        public bool IsPressed => pressed;
        public bool IsHolding => holding;

        public static int Levels(X3BuyStep step) => step == X3BuyStep.One ? 1 : step == X3BuyStep.Ten ? 10 : step == X3BuyStep.TwentyFive ? 25 : int.MaxValue;

        public void Press(float now)
        {
            pressed = true;
            holding = false;
            pressTime = now;
            nextRepeat = now + HoldDelay;
        }

        /// <summary>Steps due at <paramref name="now"/> while held (0 or more). Call every frame.</summary>
        public int Update(float now)
        {
            if (!pressed)
            {
                return 0;
            }

            var steps = 0;
            while (now >= nextRepeat)
            {
                holding = true;
                steps++;
                nextRepeat += RepeatInterval;
            }

            return steps;
        }

        /// <summary>Release on the button: a tap buys one step, the end of a hold buys nothing more.</summary>
        public int Release(float now)
        {
            if (!pressed)
            {
                return 0;
            }

            var steps = Update(now);
            var tap = !holding && steps == 0;
            pressed = false;
            holding = false;
            return tap ? 1 : steps;
        }

        /// <summary>Pointer left the button, Escape or focus lost: nothing pending is bought and the repeat stops.</summary>
        public void Cancel()
        {
            pressed = false;
            holding = false;
        }

        /// <summary>Enter or Space: exactly one step.</summary>
        public static int Key() => 1;
    }

    /// <summary>The motion modes of the slice (FR-030, FR-030a) with the proposal's semantics.</summary>
    public enum X3Motion
    {
        Full = 0,
        Reduced = 1,
        Off = 2,
    }
}

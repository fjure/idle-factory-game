using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    public enum FirstMachineStatus
    {
        /// <summary>The direction has a valid profile and a first machine: it can be drawn.</summary>
        Ready = 0,

        /// <summary>No profile or no layout for this direction yet (direction C before T626).</summary>
        NoFirstMachine = 1,

        /// <summary>The profile or its catalog failed validation (contracts/look-profile.md rule 3: no fallback to another profile).</summary>
        Invalid = 2,
    }

    /// <summary>What the first-machine showcase knows about one direction: its profile, its layered layout and whether it can be shown (a coded message when not).</summary>
    public sealed class FirstMachineEntry
    {
        public FirstMachineEntry(string directionId, LookProfile profile, LayeredMachineLayout layout, FirstMachineStatus status, string message, PresentationSpriteCatalog catalog,
            GameObject meshPrefab = null)
        {
            MeshPrefab = meshPrefab;
            DirectionId = directionId;
            Profile = profile;
            Layout = layout;
            Status = status;
            Message = message ?? string.Empty;
            Catalog = catalog;
        }

        public string DirectionId { get; }

        public LookProfile Profile { get; }

        public LayeredMachineLayout Layout { get; }

        public FirstMachineStatus Status { get; }

        /// <summary>The line the showcase shows for a direction that is not <see cref="FirstMachineStatus.Ready"/>; empty when ready.</summary>
        public string Message { get; }

        /// <summary>The validated catalog of the profile, or null when the entry is not ready.</summary>
        public PresentationSpriteCatalog Catalog { get; }

        public bool IsReady => Status == FirstMachineStatus.Ready;

        /// <summary>The Miner mesh prefab of the profile's mesh set (direction C, T626), or null for a sprite direction.</summary>
        public GameObject MeshPrefab { get; }

        /// <summary>True for a direction that draws a mesh (it has no layered layout).</summary>
        public bool IsMesh => MeshPrefab != null;
    }

    /// <summary>The rectangles of the showcase controls in UI points (origin top left, y down), and the height the control panel needs.</summary>
    public readonly struct ShowcaseControlRects
    {
        public ShowcaseControlRects(Rect[] directions, Rect back, Rect state, Rect upgrade, Rect reducedMotion, Rect scaleDown, Rect scaleUp, Rect fit, Rect info, float panelHeight,
            Rect clay = default)
        {
            Clay = clay;
            Directions = directions;
            Back = back;
            State = state;
            Upgrade = upgrade;
            ReducedMotion = reducedMotion;
            ScaleDown = scaleDown;
            ScaleUp = scaleUp;
            Fit = fit;
            Info = info;
            PanelHeight = panelHeight;
        }

        public Rect[] Directions { get; }

        public Rect Back { get; }

        public Rect State { get; }

        public Rect Upgrade { get; }

        public Rect ReducedMotion { get; }

        public Rect ScaleDown { get; }

        public Rect ScaleUp { get; }

        public Rect Fit { get; }

        /// <summary>The clay-frame toggle of direction C (T626); the fourth cell of the view row, disabled for the sprite directions.</summary>
        public Rect Clay { get; }

        /// <summary>The text block above the buttons (profile, scale, state, frame readout).</summary>
        public Rect Info { get; }

        /// <summary>The height from the bottom edge of the screen up to the top of the info block, in points (the area the world camera must not use).</summary>
        public float PanelHeight { get; }

        /// <summary>Every button rectangle.</summary>
        public IEnumerable<Rect> Buttons()
        {
            foreach (var rect in Directions)
            {
                yield return rect;
            }

            yield return Back;
            yield return State;
            yield return Upgrade;
            yield return ReducedMotion;
            yield return ScaleDown;
            yield return ScaleUp;
            yield return Fit;
            yield return Clay;
        }
    }

    /// <summary>
    /// The pure logic of the dev-only first-machine showcase (F007 T647, owner checkpoint 2): which directions have a first machine and whether it validates, the cycle of the six
    /// machine states, the integer camera scale of a profile (look-profile rule 8) and the touch layout of the controls. The showcase driver (<c>IdleFactory.DevTools</c>) only applies these
    /// results to Unity objects. This type has no reference to a run session, a command or a save, and no asset path: the prototype profiles reach the showcase only through the dev-only scene.
    /// </summary>
    public static class FirstMachineShowcaseModel
    {
        public const string NoFirstMachineCode = "showcase.firstmachine.none";

        /// <summary>The directions the showcase offers, in switch order. C joins through the same entry when its profile exists (T626).</summary>
        public static readonly string[] DirectionIds = { "A", "B", "C" };

        /// <summary>The six machine states in cycle order. Running shows no indicator (the machine's own motion and light carry it, FR-027b).</summary>
        public static readonly MachineVisualState[] StateOrder =
        {
            MachineVisualState.Running, MachineVisualState.Waiting, MachineVisualState.MissingInput, MachineVisualState.StorageFull,
            MachineVisualState.Paused, MachineVisualState.Inactive,
        };

        /// <summary>The minimum touch target in points (the Art Bible and rule 6 floor of 44 pt, applied to the dev controls too).</summary>
        public const float MinimumTargetPoints = 44f;

        /// <summary>The reference art pixels per world unit (the F006 density D), used where no profile is drawn.</summary>
        public const int ReferencePixelsPerUnit = StateCueGeometry.ArtPixelsPerCell;

        public const float ControlHeightPoints = 48f;
        public const float MarginPoints = 8f;
        public const float GapPoints = 6f;
        public const float InfoHeightPoints = 72f;

        /// <summary>The smallest distance from the bottom of the screen to the bottom row, in points: the system gesture bar lives there (the safe-area inset alone can be 0).</summary>
        public const float MinimumBottomMarginPoints = 16f;

        /// <summary>The size of the text in the buttons and in the info block, in points, and the width bound of a glyph as a fraction of it (a conservative average for the default font).</summary>
        public const float ButtonFontPoints = 16f;

        public const float InfoFontPoints = 13f;
        public const float GlyphWidthFactor = 0.55f;

        /// <summary>The horizontal padding inside a button and the line height as a multiple of the font size, for the label-fit bound.</summary>
        public const float ButtonPaddingPoints = 12f;

        public const float LineHeightFactor = 1.3f;

        /// <summary>The largest integer camera scale offered (screen pixels per art pixel).</summary>
        public const int MaximumScale = 16;

        /// <summary>The profile id of a direction (<c>F007-A</c>).</summary>
        public static string ProfileIdOf(string directionId) => "F007-" + directionId;

        /// <summary>
        /// Resolves one direction. A missing profile or layout is <see cref="FirstMachineStatus.NoFirstMachine"/> ("direction X has no first machine"). A profile that fails its own checks or whose catalog
        /// fails validation against the profile's own requirement table, or whose layout names a key that the catalog lacks, is <see cref="FirstMachineStatus.Invalid"/> with the coded problem
        /// ("profile failed validation: lookprofile.profile.invalid: ..."). There is no fallback between profiles (rule 3): an invalid direction shows its error, never another direction's art. It assigns the catalog's [NonSerialized] runtime requirement table exactly as
        /// <see cref="LookProfileResolver"/> does before it validates; that assignment is idempotent (the same table every time) and writes no serialized field.
        /// </summary>
        public static FirstMachineEntry Describe(string directionId, LookProfile profile, LayeredMachineLayout layout)
        {
            if (profile != null && profile.DrawsMeshes)
            {
                return DescribeMesh(directionId, profile);
            }

            if (profile == null || layout == null || string.IsNullOrEmpty(layout.BaseKey))
            {
                return new FirstMachineEntry(directionId, profile, layout, FirstMachineStatus.NoFirstMachine, "Direction " + directionId + " has no first machine yet.", null);
            }

            var problem = profile.FirstProblem();
            if (problem != null)
            {
                return Invalid(directionId, profile, layout, LookProfileResolver.InvalidProfileCode + ": " + profile.Id + ": " + problem);
            }

            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            if (!catalog.Validate())
            {
                return Invalid(directionId, profile, layout, catalog.Error);
            }

            foreach (var key in layout.AllKeys())
            {
                if (!catalog.TryGetEntry(key, out _))
                {
                    return Invalid(directionId, profile, layout, LayeredMachineView.KeyUnresolvedCode + ": " + key);
                }
            }

            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                if (!catalog.TryGetEntry(key, out _))
                {
                    return Invalid(directionId, profile, layout, LayeredMachineView.KeyUnresolvedCode + ": " + key);
                }
            }

            return new FirstMachineEntry(directionId, profile, layout, FirstMachineStatus.Ready, string.Empty, catalog);
        }

        /// <summary>
        /// Resolves a direction that draws a mesh (direction C, T626). The same rule 3 applies: the profile's own checks (including its sort-order table and the S3 depth data), the
        /// glyph rows of its catalog and the mesh prefab must hold, and N1 (the dev pipeline asset of a profile that names the Universal renderer) is checked here too; any problem is
        /// <see cref="FirstMachineStatus.Invalid"/> with the coded message and nothing is drawn, no other direction's art included.
        /// </summary>
        public static FirstMachineEntry DescribeMesh(string directionId, LookProfile profile)
        {
            var problem = profile.FirstProblem() ?? profile.RendererProblem();
            if (problem != null)
            {
                return Invalid(directionId, profile, null, problem.StartsWith(LookProfile.RendererMissingCode, StringComparison.Ordinal) ? problem : LookProfileResolver.InvalidProfileCode + ": " + profile.Id + ": " + problem);
            }

            var prefab = profile.MeshPrefabFor(MeshMachineCatalog.MinerKey);
            if (prefab == null)
            {
                return Invalid(directionId, profile, null, LookProfileResolver.InvalidProfileCode + ": " + profile.Id + ": the mesh set has no Miner prefab");
            }

            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            if (!catalog.Validate())
            {
                return Invalid(directionId, profile, null, catalog.Error);
            }

            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                if (!catalog.TryGetEntry(key, out _))
                {
                    return Invalid(directionId, profile, null, LayeredMachineView.KeyUnresolvedCode + ": " + key);
                }
            }

            return new FirstMachineEntry(directionId, profile, null, FirstMachineStatus.Ready, string.Empty, catalog, prefab);
        }

        private static FirstMachineEntry Invalid(string directionId, LookProfile profile, LayeredMachineLayout layout, string code) =>
            new FirstMachineEntry(directionId, profile, layout, FirstMachineStatus.Invalid, "Direction " + directionId + ": profile failed validation: " + code, null);

        /// <summary>The next machine state of the cycle (wraps from Inactive to Running).</summary>
        public static MachineVisualState NextState(MachineVisualState state)
        {
            var index = Array.IndexOf(StateOrder, state);
            return StateOrder[(index + 1) % StateOrder.Length];
        }

        /// <summary>The readable name of a state, with the running state saying that it has no indicator.</summary>
        public static string StateLabel(MachineVisualState state)
        {
            switch (state)
            {
                case MachineVisualState.Running: return "Running (no indicator)";
                case MachineVisualState.Waiting: return "Waiting";
                case MachineVisualState.MissingInput: return "Missing input";
                case MachineVisualState.StorageFull: return "Storage full";
                case MachineVisualState.Paused: return "Paused";
                default: return "Inactive";
            }
        }

        /// <summary>
        /// The slot visual that the existing indicator view reads for one machine state: an occupied slot with the badge key of the state's cue row (the one badge precedence, FR-027) and
        /// optionally the upgrade flag. The showcase feeds <c>MachineIndicatorView</c> through a one-slot <c>SlotGridView</c> with exactly these values.
        /// </summary>
        public static SlotVisual VisualFor(MachineVisualState state, bool upgradeGlyph)
        {
            var row = StateCueSet.Default.RowFor(state);
            return new SlotVisual(0, SlotCondition.Occupied, null, null, row.BadgeKey, null, false, false, false, 0, StateLabel(state), upgradeGlyph);
        }

        /// <summary>
        /// The integer camera scale (screen pixels per art pixel, rule 8) at which <paramref name="contentWidthWorld"/> by <paramref name="contentHeightWorld"/> world units fit into the area
        /// (<paramref name="areaWidthPx"/> by <paramref name="areaHeightPx"/>) with a 6 % margin. At least 1 and at most <see cref="MaximumScale"/>; a content that does not fit even at 1 reports 1.
        /// </summary>
        public static int FitScale(float areaWidthPx, float areaHeightPx, int pixelsPerUnit, float contentWidthWorld, float contentHeightWorld)
        {
            if (pixelsPerUnit < 1 || contentWidthWorld <= 0f || contentHeightWorld <= 0f || areaWidthPx <= 0f || areaHeightPx <= 0f)
            {
                return 1;
            }

            var byWidth = areaWidthPx * 0.94f / (contentWidthWorld * pixelsPerUnit);
            var byHeight = areaHeightPx * 0.94f / (contentHeightWorld * pixelsPerUnit);
            return Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(byWidth, byHeight)), 1, MaximumScale);
        }

        /// <summary>The orthographic size that shows <paramref name="scale"/> screen pixels per art pixel of a profile with <paramref name="pixelsPerUnit"/> (the integer camera model).</summary>
        public static float OrthographicSize(float screenHeightPx, int scale, int pixelsPerUnit) =>
            screenHeightPx / (2f * Math.Max(1, scale) * Math.Max(1, pixelsPerUnit));

        /// <summary>
        /// Lays the controls out for a screen of <paramref name="widthPoints"/> by <paramref name="heightPoints"/> UI points. The insets (left, right, bottom, in points) keep the panel inside the safe
        /// area. Every button is <see cref="ControlHeightPoints"/> high and at least <see cref="MinimumTargetPoints"/> wide on any screen wider than 250 points: four rows, bottom up (scale and fit, reduced
        /// motion and upgrade glyph, state, direction), so the thumb reaches all of them on a phone. The bottom row sits max(bottom inset, <see cref="MinimumBottomMarginPoints"/>) above the edge, out of the gesture zone.
        /// </summary>
        public static ShowcaseControlRects Layout(float widthPoints, float heightPoints, float leftInset, float rightInset, float bottomInset)
        {
            var x0 = leftInset + MarginPoints;
            var width = Math.Max(1f, widthPoints - leftInset - rightInset - 2f * MarginPoints);
            var rowHeight = ControlHeightPoints;
            var bottom = heightPoints - Math.Max(bottomInset, MinimumBottomMarginPoints);
            var viewRowTop = bottom - rowHeight;
            var motionRowTop = viewRowTop - GapPoints - rowHeight;
            var stateRowTop = motionRowTop - GapPoints - rowHeight;
            var directionRowTop = stateRowTop - GapPoints - rowHeight;
            var infoTop = directionRowTop - GapPoints - InfoHeightPoints;

            var directionCount = DirectionIds.Length + 1;
            var directions = new Rect[DirectionIds.Length];
            for (var i = 0; i < directions.Length; i++)
            {
                directions[i] = Cell(x0, width, directionRowTop, rowHeight, i, directionCount);
            }

            return new ShowcaseControlRects(
                directions,
                Cell(x0, width, directionRowTop, rowHeight, DirectionIds.Length, directionCount),
                Cell(x0, width, stateRowTop, rowHeight, 0, 1),
                Cell(x0, width, motionRowTop, rowHeight, 1, 2),
                Cell(x0, width, motionRowTop, rowHeight, 0, 2),
                Cell(x0, width, viewRowTop, rowHeight, 0, 4),
                Cell(x0, width, viewRowTop, rowHeight, 1, 4),
                Cell(x0, width, viewRowTop, rowHeight, 2, 4),
                new Rect(x0, infoTop, width, InfoHeightPoints),
                heightPoints - infoTop,
                Cell(x0, width, viewRowTop, rowHeight, 3, 4));
        }

        // ---- labels (one place, so a test can bound them against their cells) ----------------------------------------------------

        public static string DirectionLabel(string id, bool selected, bool available) => (selected ? "[" + id + "]" : id) + (available ? string.Empty : " (none)");

        public const string BackLabel = "Back";
        public const string ScaleDownLabel = "Scale -";
        public const string ScaleUpLabel = "Scale +";
        public const string FitLabel = "Fit all";

        public static string ClayLabel(bool on) => "Clay: " + (on ? "on" : "off");

        public static string StateButtonLabel(MachineVisualState state) => "State: " + StateLabel(state);

        public static string UpgradeLabel(bool on) => "Upgrade glyph: " + (on ? "on" : "off");

        public static string ReducedMotionLabel(bool on) => "Reduced motion: " + (on ? "on" : "off");

        /// <summary>
        /// The info block above the buttons: three short lines (direction, profile, ppu and texture filtering; scale and fit scale; frame numbers and state), so it fits its
        /// <see cref="InfoHeightPoints"/> at portrait phone widths. The filtering (A point, B bilinear) is part of it.
        /// </summary>
        public static string InfoText(string directionId, string profileId, int pixelsPerUnit, LookFiltering filtering, int scale, int fitScale, MachineVisualState state, bool reducedMotion,
            int baseFrame, int baseFrameCount, int overlayFrame, int overlayFrameCount)
        {
            var frames = "Frame " + baseFrame + "/" + baseFrameCount + (overlayFrameCount > 0 ? " overlay " + overlayFrame + "/" + overlayFrameCount : string.Empty);
            return directionId + " " + profileId + ", " + pixelsPerUnit + " ppu, " + filtering + "\n"
                + "Scale " + scale + "x (fit " + fitScale + "x), " + StateLabel(state) + "\n"
                + frames + ", reduced motion " + (reducedMotion ? "on" : "off");
        }

        /// <summary>
        /// The info block of direction C (a mesh, T626): the same three lines as <see cref="InfoText"/> with the carriage place, the bit spin, the lamp level and the real lights in place of the frame
        /// numbers, and the clay frame flag.
        /// </summary>
        public static string MeshInfoText(string directionId, string profileId, int pixelsPerUnit, int scale, int fitScale, MachineVisualState state, bool reducedMotion,
            float carriageS, float spinDegrees, float lampLevel, int realLights, bool clay, string machineLabel = null)
        {
            return directionId + " " + profileId + (machineLabel != null ? " " + machineLabel : string.Empty) + ", " + pixelsPerUnit + " ppu, Universal renderer" + (clay ? ", CLAY" : string.Empty) + "\n"
                + "Scale " + scale + "x (fit " + fitScale + "x), " + StateLabel(state) + "\n"
                + "Rail " + carriageS.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " spin " + Mathf.RoundToInt(spinDegrees) + ", lamp "
                + lampLevel.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " (" + realLights + " light), motion " + (reducedMotion ? "reduced" : "on");
        }

        /// <summary>
        /// A conservative number of lines a label needs in a cell of <paramref name="widthPoints"/> at <paramref name="fontPoints"/> (average glyph width <see cref="GlyphWidthFactor"/> of the
        /// font size, minus the padding). The tests bound every label by 2 lines in a button and the info lines by the info block.
        /// </summary>
        public static int LinesNeeded(string text, float widthPoints, float fontPoints, float paddingPoints)
        {
            var usable = Math.Max(1f, widthPoints - paddingPoints);
            var lines = 0;
            foreach (var line in text.Split('\n'))
            {
                lines += Math.Max(1, Mathf.CeilToInt(line.Length * GlyphWidthFactor * fontPoints / usable));
            }

            return lines;
        }

        private static Rect Cell(float x0, float width, float top, float height, int index, int count)
        {
            var cell = (width - (count - 1) * GapPoints) / count;
            return new Rect(x0 + index * (cell + GapPoints), top, cell, height);
        }

        /// <summary>The UI points per screen pixel factor of the showcase: 160 dpi is one point per pixel (Android density-independent pixels); a screen that reports no dpi is 1.</summary>
        public static float PixelsPerPoint(float dpi) => dpi > 0f ? Mathf.Max(1f, dpi / 160f) : 1f;
    }
}

using UnityEngine;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>
    /// The X3.1 hall layout and the plate camera, both taken from <c>mockups/x3-1/tools/x31_blender.py</c> (<c>world_camera</c>, the slot grid) and converted from
    /// Blender (x right, y away, z up) to Unity (x right, y up, z away): (x, y, z) becomes (x, z, y).
    /// </summary>
    public static class X3Layout
    {
        public const float RowPitch = 4.4f;
        public const float ColumnX = 2.75f;
        public const float RightStagger = 0.45f;
        public const float MachineScale = 1.55f;
        public const float PlateDistance = 40f;
        public const float SensorWidth = 36f;
        public const int PlateWidth = 1440, PlateHeight = 3040;

        /// <summary>Slot centre on the floor (Unity world): even slots left, odd right, j = slot / 2 counts rows from the back; the right column is staggered.</summary>
        public static Vector3 SlotPosition(int slot)
        {
            var j = slot / 2;
            var right = slot % 2 == 1;
            var y = (5 - j) * RowPitch - 0.3f + (right ? RightStagger * RowPitch : 0f);
            return new Vector3(right ? ColumnX : -ColumnX, 0f, y);
        }

        public static Vector3 B2U(Vector3 b) => new Vector3(b.x, b.z, b.y);

        /// <summary>The plate camera: position, rotation and focal length (mm, horizontal sensor fit, 36 mm sensor) of <c>world_camera</c>.</summary>
        public static void PlateCamera(out Vector3 position, out Quaternion rotation, out float focal)
        {
            var yfront5 = (5 - 5) * RowPitch - RowPitch / 2f - 0.3f;
            var ydep = 5 * RowPitch + 2.2f;
            var pts = new[] { new Vector3(-5.6f, yfront5 - 2.2f, 0f), new Vector3(5.6f, yfront5 - 2.2f, 0f), new Vector3(-5.6f, ydep + 2.4f, 4.6f), new Vector3(5.6f, ydep + 2.4f, 4.6f) };
            var rx = 44f * Mathf.Deg2Rad;
            var rz = 11f * Mathf.Deg2Rad;
            // Blender Euler XYZ: R = Rz * Ry * Rx
            Vector3 Rot(Vector3 v)
            {
                var y1 = v.y * Mathf.Cos(rx) - v.z * Mathf.Sin(rx);
                var z1 = v.y * Mathf.Sin(rx) + v.z * Mathf.Cos(rx);
                var x1 = v.x;
                return new Vector3(x1 * Mathf.Cos(rz) - y1 * Mathf.Sin(rz), x1 * Mathf.Sin(rz) + y1 * Mathf.Cos(rz), z1);
            }

            var right = Rot(Vector3.right);
            var up = Rot(new Vector3(0f, 1f, 0f));
            var fwd = Rot(new Vector3(0f, 0f, -1f));
            float umin = float.MaxValue, umax = float.MinValue, vmin = float.MaxValue, vmax = float.MinValue;
            foreach (var p in pts)
            {
                var u = Vector3.Dot(p, right);
                var v = Vector3.Dot(p, up);
                umin = Mathf.Min(umin, u);
                umax = Mathf.Max(umax, u);
                vmin = Mathf.Min(vmin, v);
                vmax = Mathf.Max(vmax, v);
            }

            var width = (umax - umin) * 1.02f;
            focal = SensorWidth * PlateDistance / width;
            var visH = width * PlateHeight / PlateWidth;
            var c = right * ((umax + umin) / 2f) + up * ((vmax + vmin) / 2f + 0.06f * visH);
            var loc = c - fwd * PlateDistance;
            position = B2U(loc);
            rotation = Quaternion.LookRotation(B2U(fwd), B2U(up));
        }
    }

    /// <summary>
    /// The adaptive portrait camera (brief section 2): the plate camera's pose never changes; zoom is the focal length and scrolling is the lens shift. Both are pure
    /// image-plane transforms, so the camera-locked plate and the 3D machines stay registered at every zoom and scroll position.
    /// </summary>
    public sealed class X3SliceCamera
    {
        public const float MaxZoom = 3.2f;

        private readonly Camera cam;
        private readonly float baseFocal;
        private Vector2 viewportPerShift = Vector2.one;

        public float Zoom { get; private set; } = 1f;
        public Vector2 Shift { get; private set; }
        public Camera Camera => cam;

        public X3SliceCamera(Camera camera)
        {
            cam = camera;
            X3Layout.PlateCamera(out var pos, out var rot, out baseFocal);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.usePhysicalProperties = true;
            cam.sensorSize = new Vector2(X3Layout.SensorWidth, 24f);
            cam.gateFit = Camera.GateFitMode.Horizontal;
            cam.focalLength = baseFocal;
            cam.lensShift = Vector2.zero;
            cam.nearClipPlane = 5f;
            cam.farClipPlane = 300f;
            Calibrate();
        }

        public float BaseFocal => baseFocal;

        /// <summary>Lowest zoom: the plate frame (1440 x 3040) must cover the screen height as well as its width.</summary>
        public float MinZoom
        {
            get
            {
                var screenH = (float)Mathf.Max(1, cam.pixelHeight) / Mathf.Max(1, cam.pixelWidth);
                var plateH = (float)X3Layout.PlateHeight / X3Layout.PlateWidth;
                return Mathf.Max(1f, screenH / plateH);
            }
        }

        /// <summary>Measures how far one unit of lens shift moves the image in viewport units (the convention is measured, not assumed).</summary>
        public void Calibrate()
        {
            var probe = cam.transform.position + cam.transform.forward * X3Layout.PlateDistance;
            var keep = cam.lensShift;
            cam.lensShift = Vector2.zero;
            var a = cam.WorldToViewportPoint(probe);
            cam.lensShift = new Vector2(0.1f, 0.1f);
            var b = cam.WorldToViewportPoint(probe);
            cam.lensShift = keep;
            viewportPerShift = new Vector2(Mathf.Abs(b.x - a.x) > 1e-5f ? (b.x - a.x) / 0.1f : 1f, Mathf.Abs(b.y - a.y) > 1e-5f ? (b.y - a.y) / 0.1f : 1f);
        }

        public void Set(float zoom, Vector2 shift)
        {
            Zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            cam.focalLength = baseFocal * Zoom;
            Shift = shift;
            cam.lensShift = shift;
            Clamp();
        }

        /// <summary>Pans by a screen delta in pixels (drag: the world follows the finger).</summary>
        public void PanPixels(Vector2 deltaPixels)
        {
            var dv = new Vector2(deltaPixels.x / Mathf.Max(1, cam.pixelWidth), deltaPixels.y / Mathf.Max(1, cam.pixelHeight));
            Set(Zoom, Shift + new Vector2(dv.x / viewportPerShift.x, dv.y / viewportPerShift.y));
        }

        /// <summary>Zooms about a screen point (pixels), keeping the world point under it fixed.</summary>
        public void ZoomAbout(float factor, Vector2 screenPixels)
        {
            var before = new Vector2(screenPixels.x / Mathf.Max(1, cam.pixelWidth), screenPixels.y / Mathf.Max(1, cam.pixelHeight));
            // in viewport terms a focal change scales about the shifted principal point: v' = c + (v - c) * k, with c = 0.5 + shift * viewportPerShift
            var oldZoom = Zoom;
            var newZoom = Mathf.Clamp(Zoom * factor, MinZoom, MaxZoom);
            var k = newZoom / oldZoom;
            var c = new Vector2(0.5f + Shift.x * viewportPerShift.x, 0.5f + Shift.y * viewportPerShift.y);
            var after = c + (before - c) * k;
            var corr = before - after;
            Set(newZoom, Shift + new Vector2(corr.x / viewportPerShift.x, corr.y / viewportPerShift.y));
        }

        /// <summary>Moves the image so a world point lands at a viewport position (0..1).</summary>
        public void Place(Vector3 world, Vector2 viewport)
        {
            var v = (Vector2)cam.WorldToViewportPoint(world);
            var d = viewport - v;
            Set(Zoom, Shift + new Vector2(d.x / viewportPerShift.x, d.y / viewportPerShift.y));
        }

        /// <summary>Keeps the plate frame covering the whole screen: the visible window may not leave the plate.</summary>
        private void Clamp()
        {
            // the plate frame in viewport units at this zoom and shift: centre c, half extents 0.5 * Zoom (x) and 0.5 * Zoom * plateAspect / screenAspect (y)
            var screenH = (float)Mathf.Max(1, cam.pixelHeight) / Mathf.Max(1, cam.pixelWidth);
            var plateH = (float)X3Layout.PlateHeight / X3Layout.PlateWidth;
            var hx = 0.5f * Zoom;
            var hy = 0.5f * Zoom * plateH / screenH;
            var c = new Vector2(0.5f + Shift.x * viewportPerShift.x, 0.5f + Shift.y * viewportPerShift.y);
            var cx = hx >= 0.5f ? Mathf.Clamp(c.x, 1f - hx, hx) : 0.5f;
            var cy = hy >= 0.5f ? Mathf.Clamp(c.y, 1f - hy, hy) : 0.5f;
            var s = new Vector2((cx - 0.5f) / viewportPerShift.x, (cy - 0.5f) / viewportPerShift.y);
            Shift = s;
            cam.lensShift = s;
        }

        /// <summary>The projected rectangle of world bounds in screen pixels (origin bottom-left).</summary>
        public Rect ScreenRect(Bounds b)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var s = (Vector2)cam.WorldToScreenPoint(p);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}

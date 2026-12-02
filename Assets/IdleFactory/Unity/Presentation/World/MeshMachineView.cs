using System;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Draws one machine of look C from its mesh prefab (F007 T626; contracts/look-profile.md rules 3, 7 and 9; FR-008, FR-020, FR-021, brief C sections 3, 4, 7 and 8). It is the mesh counterpart of
    /// <see cref="LayeredMachineView"/>: the prefab comes from the look profile's mesh set and the view puts it on the dimetric ground (<see cref="MeshDepthSettings.GroundRotation"/>) at a depth that
    /// follows its plate (S3, <see cref="MeshDepthSettings.DepthFor"/>), sorts it among the sprites by the profile's <see cref="SortOrderTable"/> (the mesh in the transparent queue with its
    /// sorting layer and the row's order, route (b) of the C1 spike), draws its contact-shadow blob below every mesh, drives the moving parts from the presentation clock (<see cref="MinerMotion"/>;
    /// reduced motion pins frame 0) and sets the emissive level of the lamp lenses. The prefab is found by node names: <c>Body</c>, <c>Carriage</c>, <c>Spinner</c> (meshes), <c>RailStart</c>,
    /// <c>RailEnd</c>, <c>SpinnerPivot</c>, <c>LampWork</c> (empties) and an optional <c>Blob</c> sprite child; a missing node fails closed (<see cref="Problem"/>, nothing drawn). The view owns one
    /// material instance of the toon material (the emissive level is a material property, which keeps SRP Batcher compatibility; a property block would not) and never touches the shared asset.
    /// It decides nothing about the simulation. The steady path allocates nothing.
    /// </summary>
    public sealed class MeshMachineView : MonoBehaviour
    {
        public const string MeshMissingCode = "presentation.mesh.invalid";
        public const string BodyName = "Body";
        public const string CarriageName = "Carriage";
        public const string SpinnerName = "Spinner";
        public const string RailStartName = "RailStart";
        public const string RailEndName = "RailEnd";
        public const string SpinnerPivotName = "SpinnerPivot";
        public const string SpinnerAxisName = "SpinnerAxis";
        public const string LampName = "LampWork";
        public const string BlobName = "Blob";

        private static readonly int EmissiveIntensityId = Shader.PropertyToID("_EmissiveIntensity");
        private static readonly int RootDepthId = Shader.PropertyToID("_RootDepth");
        private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");

        /// <summary>How far in front of the sprite plane a lamp light hovers in ground-plane light space (the C1 spike's lamp z of -1.2).</summary>
        public const float LampHover = 1.2f;

        private GameObject instance;
        private Transform modelRoot;
        private Transform carriage;
        private Transform spinner;
        private Transform lamp;
        private Vector3 carriageRest;
        private Vector3 spinnerRest;
        private Quaternion spinnerRestRotation;
        private Vector3 railDirection;
        private float railLength;
        private Vector3 spinnerPivot;
        private MeshRenderer[] renderers = Array.Empty<MeshRenderer>();
        private Material toonInstance;
        private Material clayMaterial;
        private Material clayInstance;
        private SpriteRenderer blob;
        private SortOrderTable sorts;
        private MeshDepthSettings depth;
        private int meshLayerId;
        private float lampLevel = 1f;
        private bool clay;
        private float lastCarriageS = float.NaN;
        private float lastSpin = float.NaN;
        private MeshMachineSpec spec = MeshMachineCatalog.Miner;
        private Vector3 spinAxis;
        private float restS;
        private bool ridesCarriage;

        /// <summary>The spec of the machine drawn now (T627; the Miner until another is configured).</summary>
        public MeshMachineSpec Spec => spec;

        /// <summary>The coded problem of the last <see cref="Configure"/>, or empty when the view is ready.</summary>
        public string Problem { get; private set; } = "The mesh machine view has not been configured.";

        public bool IsConfigured { get; private set; }

        /// <summary>The root depth of the mesh now (S3).</summary>
        public float RootDepth => modelRoot != null ? modelRoot.position.z : 0f;

        public MeshRenderer[] MeshRenderers => renderers;

        public SpriteRenderer BlobRenderer => blob;

        public Transform ModelRoot => modelRoot;

        public Transform CarriageTransform => carriage;

        public Transform SpinnerTransform => spinner;

        public Material ToonMaterialInstance => toonInstance;

        public bool ClayShown => clay;

        /// <summary>The carriage place on the rail and the bit spin that the last <see cref="Advance"/> applied.</summary>
        public float CarriageS => lastCarriageS;

        public float SpinDegrees => lastSpin;

        /// <summary>The current emissive level of the lamp lenses (0 to 1).</summary>
        public float LampLevel => lampLevel;

        /// <summary>The world position of the work lamp lens.</summary>
        public Vector3 LampWorldPosition => lamp != null ? lamp.position : transform.position;

        /// <summary>
        /// Where the lamp pool puts this machine's real light: at the lens on screen, hovering <see cref="LampHover"/> in front of the sprite plane in ground-plane light space (the mesh
        /// shader removes the root depth of the mesh before it reads the lamps, and the lit floor sprites sit at z = 0, so both are lit with the same distance maths).
        /// </summary>
        public Vector3 LampLightPosition => lamp != null ? new Vector3(lamp.position.x, lamp.position.y, -LampHover) : transform.position;

        /// <summary>
        /// The explicit sprite material of the blob (finding F1: under the Universal renderer every sprite renderer needs an explicit material, because the default one exists only in the editor).
        /// The showcase gives the same material to the plate and the indicators. Null when the prefab has no blob.
        /// </summary>
        public Material SpriteMaterial => blob != null ? blob.sharedMaterial : null;

        /// <summary>The world rectangle that the meshes and the blob cover (screen x and y).</summary>
        public Rect WorldRect
        {
            get
            {
                var has = false;
                var min = Vector2.zero;
                var max = Vector2.zero;
                for (var i = 0; i < renderers.Length; i++)
                {
                    Include(renderers[i].bounds, ref has, ref min, ref max);
                }

                if (blob != null && blob.enabled)
                {
                    Include(blob.bounds, ref has, ref min, ref max);
                }

                return has ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : default;
            }
        }

        private static void Include(Bounds bounds, ref bool has, ref Vector2 min, ref Vector2 max)
        {
            if (!has)
            {
                min = bounds.min;
                max = bounds.max;
                has = true;
                return;
            }

            min = Vector2.Min(min, bounds.min);
            max = Vector2.Max(max, bounds.max);
        }

        /// <summary>
        /// Instantiates the prefab and finds its parts. Returns false with <see cref="Problem"/> set (a coded message) when a node is missing; nothing is drawn then. The material of the prefab's
        /// renderers is copied once into this view's own instance. <paramref name="clayShader"/> may be null (no clay frame).
        /// </summary>
        public bool Configure(GameObject prefab, SortOrderTable sortOrders, MeshDepthSettings depthSettings, Material clayFrameMaterial, MeshMachineSpec machineSpec = null)
        {
            Clear();
            if (prefab == null || sortOrders == null || depthSettings == null)
            {
                Problem = MeshMissingCode + ": the mesh prefab, the sort-order table or the depth data is missing";
                return false;
            }

            spec = machineSpec ?? MeshMachineCatalog.Miner;

            sorts = sortOrders;
            meshLayerId = SortingLayer.NameToID(sortOrders.MeshLayer);
            depth = depthSettings;
            clayMaterial = clayFrameMaterial;
            instance = Instantiate(prefab, transform);
            instance.name = prefab.name;
            modelRoot = instance.transform;

            var required = spec.RequiredNodes;
            foreach (var name in required)
            {
                if (CountNamed(modelRoot, name) > 1)
                {
                    return Fail(MeshMissingCode + ": the mesh prefab has more than one node " + name);
                }

                if (Find(modelRoot, name) == null)
                {
                    return Fail(MeshMissingCode + ": the mesh prefab has no node " + name);
                }
            }

            lamp = Find(modelRoot, LampName);
            if (spec.HasRig)
            {
                carriage = Find(modelRoot, CarriageName);
                spinner = Find(modelRoot, SpinnerName);
            }

            renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || renderers[0].sharedMaterial == null)
            {
                return Fail(MeshMissingCode + ": the mesh prefab has no mesh renderer with a material");
            }

            foreach (var renderer in renderers)
            {
                if (!ReferenceEquals(renderer.sharedMaterial, renderers[0].sharedMaterial))
                {
                    return Fail(MeshMissingCode + ": the mesh renderers of the prefab do not share one material (one material, one SetPass)");
                }
            }

            var blobTransform = Find(modelRoot, BlobName);
            if (blobTransform != null)
            {
                var blobRenderer = blobTransform.GetComponent<SpriteRenderer>();
                if (blobRenderer == null)
                {
                    return Fail(MeshMissingCode + ": the Blob node has no sprite renderer");
                }

                blob = blobRenderer;
                blobTransform.SetParent(transform, false);
            }

            if (spec.HasRig)
            {
                var railStart = Find(modelRoot, RailStartName);
                var railEnd = Find(modelRoot, RailEndName);
                var pivot = Find(modelRoot, SpinnerPivotName);
                var delta = railEnd.localPosition - railStart.localPosition;
                railLength = delta.magnitude;
                if (railLength < 0.01f)
                {
                    return Fail(MeshMissingCode + ": the feed rail has no length");
                }

                railDirection = delta / railLength;
                spinnerPivot = pivot.localPosition;
                var axisNode = spec.Motion == MeshMotionProfile.Miner ? null : Find(modelRoot, SpinnerAxisName);
                spinAxis = axisNode != null ? (axisNode.localPosition - pivot.localPosition).normalized : railDirection;
                carriageRest = carriage.localPosition;
                spinnerRest = spinner.localPosition;
                spinnerRestRotation = spinner.localRotation;
                restS = MeshMotion.RestS(spec.Motion);
                ridesCarriage = MeshMotion.SpinRidesCarriage(spec.Motion);
            }

            toonInstance = new Material(renderers[0].sharedMaterial) { name = renderers[0].sharedMaterial.name + " (instance)" };
            if (spec.EmissiveTint.HasValue)
            {
                toonInstance.SetColor(EmissiveColorId, spec.EmissiveTint.Value);
            }

            if (clayMaterial != null)
            {
                // The clay frame sits in the same render queue as the toon material (route (b): the transparent queue, so that the sorting layer and order place the mesh among the sprites). A clay
                // material left in the geometry queue is drawn before the floor sprites, which then cover it (T626 remediation F1).
                clayInstance = new Material(clayMaterial) { name = clayMaterial.name + " (instance)", renderQueue = toonInstance.renderQueue };
            }

            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = toonInstance;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.allowOcclusionWhenDynamic = false;
            }

            modelRoot.localRotation = depth.GroundRotation();
            IsConfigured = true;
            Problem = string.Empty;
            Place(Vector2.zero, 0f, 0);
            lampLevel = -1f;
            SetLampLevel(1f);
            Advance(0, true);
            return true;
        }

        private bool Fail(string problem)
        {
            Problem = problem;
            var message = problem;
            Clear();
            spec = MeshMachineCatalog.Miner;
            Problem = message;
            return false;
        }

        private static int CountNamed(Transform root, string name)
        {
            var count = root.name == name ? 1 : 0;
            for (var i = 0; i < root.childCount; i++)
            {
                count += CountNamed(root.GetChild(i), name);
            }

            return count;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = Find(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>
        /// Puts the machine on its plate: the root at the plate centre with the depth of S3 (<c>z = zBase + (plateY - yFrontRow) x cot(e)</c>), every mesh renderer at the row's mesh order on the mesh layer,
        /// the blob at the plate centre on the floor plane below every mesh.
        /// </summary>
        public void Place(Vector2 plateCentre, float yFrontRow, int sortKey)
        {
            if (!IsConfigured)
            {
                return;
            }

            var rootDepth = depth.DepthFor(plateCentre.y, yFrontRow);
            modelRoot.position = new Vector3(plateCentre.x, plateCentre.y, rootDepth);
            if (toonInstance != null)
            {
                toonInstance.SetFloat(RootDepthId, rootDepth);
            }
            foreach (var renderer in renderers)
            {
                renderer.sortingLayerID = meshLayerId;
                renderer.sortingOrder = sorts.MeshOrder(sortKey);
            }

            if (blob != null)
            {
                blob.transform.position = new Vector3(plateCentre.x, plateCentre.y, 0f);
                blob.sortingLayerID = meshLayerId;
                blob.sortingOrder = sorts.BlobOrder;
            }
        }

        /// <summary>
        /// Shows the moving parts at the presentation time (the same clock as every other look). Reduced motion and a machine that is not running show frame 0: the carriage at its rest place and the turning part
        /// still (checkpoint-2 finding 2; <see cref="LayeredMachineView.Advance"/> does the same for sprites). A static machine (the Depot) has nothing to move. Allocation-free.
        /// </summary>
        public void Advance(long presentationMilliseconds, bool reducedMotion, bool running = true)
        {
            if (!IsConfigured)
            {
                return;
            }

            MeshMotion.Pose(spec.Motion, presentationMilliseconds, reducedMotion, running, out var s, out var spin);
            if (!spec.HasRig)
            {
                lastCarriageS = s;
                lastSpin = spin;
                return;
            }

            if (Mathf.Approximately(s, lastCarriageS) && Mathf.Approximately(spin, lastSpin))
            {
                return;
            }

            lastCarriageS = s;
            lastSpin = spin;
            var shift = railDirection * ((s - restS) * railLength);
            carriage.localPosition = carriageRest + shift;
            var turn = Quaternion.AngleAxis(spin, spinAxis);
            spinner.localRotation = turn * spinnerRestRotation;
            spinner.localPosition = spinnerRest + (ridesCarriage ? shift : Vector3.zero) + (spinnerPivot - turn * spinnerPivot);
        }

        /// <summary>The emissive level of the lamp lenses (the lamp level of the machine state, 0 to 1).</summary>
        public void SetLampLevel(float level)
        {
            var clamped = Mathf.Clamp01(level);
            if (clamped == lampLevel)
            {
                return;
            }

            lampLevel = clamped;
            if (toonInstance != null)
            {
                toonInstance.SetFloat(EmissiveIntensityId, lampLevel);
            }
        }

        /// <summary>The clay frame (brief C section 7): the same mesh, pose, camera and scale with the neutral clay material instead of the toon material. Blob and sprites are not part of it.</summary>
        public void SetClay(bool on)
        {
            if (!IsConfigured)
            {
                return;
            }

            clay = on && clayInstance != null;
            var material = clay ? clayInstance : toonInstance;
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = material;
            }

            if (blob != null)
            {
                blob.enabled = !clay;
            }
        }

        public void SetVisible(bool visible)
        {
            if (instance != null)
            {
                instance.SetActive(visible);
            }

            if (blob != null)
            {
                blob.enabled = visible && !clay;
            }
        }

        /// <summary>Sets the explicit sprite material on the blob (and is what the showcase reads back for the other sprites); null keeps the prefab's own.</summary>
        public void SetSpriteMaterial(Material material)
        {
            if (blob != null && material != null)
            {
                blob.sharedMaterial = material;
            }
        }

        /// <summary>Destroys the instance and the material copy.</summary>
        public void Clear()
        {
            if (blob != null)
            {
                Discard(blob.gameObject);
            }

            if (instance != null)
            {
                Discard(instance);
            }

            if (toonInstance != null)
            {
                Discard(toonInstance);
            }

            if (clayInstance != null)
            {
                Discard(clayInstance);
            }

            instance = null;
            modelRoot = null;
            blob = null;
            toonInstance = null;
            clayInstance = null;
            renderers = Array.Empty<MeshRenderer>();
            carriage = spinner = lamp = null;
            spec = MeshMachineCatalog.Miner;
            clay = false;
            lastCarriageS = float.NaN;
            lastSpin = float.NaN;
            IsConfigured = false;
            Problem = "The mesh machine view has not been configured.";
        }

        private static void Discard(UnityEngine.Object target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private void OnDestroy() => Clear();
    }
}

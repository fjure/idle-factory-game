using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// The light of look C in the real world (T650). The mesh machines are lit meshes, and the shipped scene has no key light and no ambient for them, so the look owns both: while a <see cref="MeshMachineWorld"/> is
    /// active there is exactly one directional key light (<see cref="DuskKeyLight"/>) and the flat ambient of <see cref="DuskKeyLight.AmbientColour"/>. Acquiring saves the ambient the scene had; releasing (the world is
    /// disposed: a sprite look is applied, the profile is refused or the grid is destroyed) destroys the light and restores that ambient. Acquiring again while a world holds it moves the ownership and adds no second light.
    /// Invariant: at most ONE mesh world is live and holds the light at a time. The shipped flow keeps it because <c>SlotGridView.UseMeshMachines</c> disposes the old world before the new one acquires; a second world that acquires
    /// while another live owner still holds the light is a caller bug, reported by <see cref="DoubleOwnerWarning"/> (the light is still moved to the newer world, so nothing is duplicated).
    /// </summary>
    public static class MeshLookLighting
    {
        public const string KeyLightName = "Look C Key Light";
        public const string DoubleOwnerWarning = "lookc.lighting.double-owner: a second mesh world acquired the look C light while another world still holds it; the grid must dispose the old world first.";

        private static MeshMachineWorld owner;
        private static Light keyLight;
        private static bool ambientSaved;
        private static AmbientMode savedMode;
        private static Color savedLight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAtStart()
        {
            owner = null;
            keyLight = null;
            ambientSaved = false;
        }

        /// <summary>The key light while a mesh world holds it, or null.</summary>
        public static Light KeyLight => keyLight;

        /// <summary>True while a mesh world holds the light and the ambient.</summary>
        public static bool Active => ambientSaved;

        public static void Acquire(MeshMachineWorld world)
        {
            if (world == null)
            {
                return;
            }

            if (owner != null && !ReferenceEquals(owner, world))
            {
                Debug.LogWarning(DoubleOwnerWarning);
            }

            if (!ambientSaved)
            {
                savedMode = RenderSettings.ambientMode;
                savedLight = RenderSettings.ambientLight;
                ambientSaved = true;
            }

            owner = world;
            if (keyLight == null)
            {
                var keyObject = new GameObject(KeyLightName);
                keyObject.transform.rotation = DuskKeyLight.LightRotation();
                keyLight = keyObject.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.color = DuskKeyLight.Colour;
                keyLight.intensity = DuskKeyLight.Intensity;
                keyLight.shadows = LightShadows.None;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = DuskKeyLight.AmbientColour;
        }

        /// <summary>Releases the light when <paramref name="world"/> holds it; any other world is ignored (an older world disposed after a newer one acquired).</summary>
        public static void Release(MeshMachineWorld world)
        {
            if (!ambientSaved || !ReferenceEquals(owner, world))
            {
                return;
            }

            if (keyLight != null)
            {
                keyLight.gameObject.SetActive(false); // Destroy is deferred to the end of the frame; a light that is about to go must not shine or count
                if (Application.isPlaying)
                {
                    Object.Destroy(keyLight.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(keyLight.gameObject);
                }
            }

            keyLight = null;
            owner = null;
            ambientSaved = false;
            RenderSettings.ambientMode = savedMode;
            RenderSettings.ambientLight = savedLight;
        }
    }
}

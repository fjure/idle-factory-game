using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>One machine of a look that draws layered machines (T623): the catalog key the world asks for and the layers that draw it.</summary>
    [Serializable]
    public sealed class LayeredMachineBinding
    {
        public string key;
        public LayeredMachineLayout layout;

        public LayeredMachineBinding()
        {
        }

        public LayeredMachineBinding(string key, LayeredMachineLayout layout)
        {
            this.key = key;
            this.layout = layout;
        }
    }

    /// <summary>
    /// The layered machines of a look profile (T623, direction B): one <see cref="LayeredMachineLayout"/> per catalog key that the world asks for (a machine body key, or a depot key per stage and
    /// fill state) and the two blend materials of the emissive and shadow layers. The world views (<c>SlotGridView</c>, <c>DepotLinkView</c>) draw a key that has a binding with a
    /// <see cref="LayeredMachineView"/> and every other key as before, so the F006, A and C looks never see this type. Presentation data only; the tooling copies it from the pipeline manifests.
    /// </summary>
    [Serializable]
    public sealed class LayeredMachineSet
    {
        [SerializeField] private LayeredMachineBinding[] bindings;
        [Tooltip("Additive material of the emissive layers (LayeredSpriteBlend, additive).")]
        [SerializeField] private Material additiveMaterial;
        [Tooltip("Multiply material of the shadow layers (LayeredSpriteBlend, multiply).")]
        [SerializeField] private Material multiplyMaterial;

        public LayeredMachineSet()
        {
        }

        public LayeredMachineSet(LayeredMachineBinding[] bindings, Material additiveMaterial, Material multiplyMaterial)
        {
            this.bindings = bindings;
            this.additiveMaterial = additiveMaterial;
            this.multiplyMaterial = multiplyMaterial;
        }

        public LayeredMachineBinding[] Bindings => bindings ?? Array.Empty<LayeredMachineBinding>();

        public int Count => bindings == null ? 0 : bindings.Length;

        public Material AdditiveMaterial => additiveMaterial;

        public Material MultiplyMaterial => multiplyMaterial;

        /// <summary>The layout bound to <paramref name="key"/>, or false when the look draws that key as a plain sprite. Allocation-free.</summary>
        public bool TryGet(string key, out LayeredMachineLayout layout)
        {
            if (key != null && bindings != null)
            {
                for (var i = 0; i < bindings.Length; i++)
                {
                    var binding = bindings[i];
                    if (binding != null && string.Equals(binding.key, key, StringComparison.Ordinal))
                    {
                        layout = binding.layout;
                        return layout != null;
                    }
                }
            }

            layout = null;
            return false;
        }

        /// <summary>The first problem of the set as data (an empty or duplicate key, a missing layout or blend material), or null when it is sound. The catalog is checked by <see cref="CatalogProblem"/>.</summary>
        public string FirstProblem()
        {
            if (Count == 0)
            {
                return null;
            }

            if (additiveMaterial == null || multiplyMaterial == null)
            {
                return "layeredMachines: the additive and multiply blend materials are required";
            }

            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var binding in bindings)
            {
                if (binding == null || string.IsNullOrEmpty(binding.key) || binding.layout == null || string.IsNullOrEmpty(binding.layout.BaseKey))
                {
                    return "layeredMachines: a binding has no key or no layout";
                }

                if (!seen.Add(binding.key))
                {
                    return "layeredMachines: the key " + binding.key + " is bound twice";
                }
            }

            return null;
        }

        /// <summary>The first layer key of any binding that the catalog does not carry (fail closed, rule 3), or null when every layer resolves.</summary>
        public string CatalogProblem(PresentationSpriteCatalog catalog)
        {
            if (Count == 0)
            {
                return null;
            }

            foreach (var binding in bindings)
            {
                foreach (var layerKey in binding.layout.AllKeys())
                {
                    if (catalog == null || !catalog.TryGetEntry(layerKey, out _))
                    {
                        return "layeredMachines: " + binding.key + " needs the layer " + layerKey + ", which the catalog does not carry";
                    }
                }
            }

            return null;
        }
    }
}

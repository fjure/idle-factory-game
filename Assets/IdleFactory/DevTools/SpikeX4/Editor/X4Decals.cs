using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    public static partial class D2SpikeBuilder
    {
        private const string PoolDir = X4Art + "/pools/";

#pragma warning disable CS0649 // Filled by JsonUtility from the two Blender manifests.
        [Serializable] private class BakeEntries { public BakeEntry[] items; }
        [Serializable] private class BakeEntry { public string name; public float[] emissionTint; public bool hasEmission; }
        [Serializable] private class PoolMap { public string file; public float half, peak, dy; }
        [Serializable] private class PoolMaps { public PoolMap floor, blob; public PoolMap[] walls; }
#pragma warning restore CS0649

        private sealed class Decals
        {
            public readonly List<GameObject> pools = new List<GameObject>();
            public readonly List<int> lightIndices = new List<int>();
            public readonly List<Material> materials = new List<Material>();
            public readonly List<GameObject> blobs = new List<GameObject>();
        }

        private static Texture2D RequiredMap(string path) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new FileNotFoundException(path);

        private static Material VariantMaterial(string name, string shaderName, string texture)
        {
            var path = X4Generated + "/Materials/X4_" + name + ".mat";
            var shader = Shader.Find("IdleFactory/Spike/X4/" + shaderName);
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Missing or invalid shader " + shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", RequiredMap(texture));
            EditorUtility.SetDirty(material);
            return material;
        }

        // Clip in the source plane before converting axis signs. Keep the original UVs at each cut.
        private static Mesh DecalQuad(string name, Vector2 center, float half, Rect clip, Func<float, float, Vector3> project)
        {
            var min = Vector2.Max(center - Vector2.one * half, clip.min);
            var max = Vector2.Min(center + Vector2.one * half, clip.max);
            if (min.x >= max.x || min.y >= max.y) throw new InvalidOperationException("Empty decal " + name);
            var corners = new[] { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
            var path = X4Generated + "/Meshes/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.vertices = corners.Select(p => project(p.x, p.y)).ToArray();
            mesh.uv = corners.Select(p => (p - center) / (2f * half) + Vector2.one * 0.5f).ToArray();
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject DecalObject(Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(mesh.name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static Decals BuildDecals(Transform env, List<Light> lights, List<GameObject> machines)
        {
            EnsureFolder(X4Generated + "/Meshes");
            var maps = JsonUtility.FromJson<PoolMaps>(File.ReadAllText(PoolDir + "pools.json"));
            foreach (var map in maps.walls.Concat(new[] { maps.floor, maps.blob }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(PoolDir + map.file);
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }

            var result = new Decals();
            var floorTop = env.Find("Tile0_0").GetComponentsInChildren<MeshRenderer>(true).Max(r => r.bounds.max.y);
            var hall = Rect.MinMaxRect(-8, -6, 6, 8);
            var extended = Rect.MinMaxRect(-10, -16, 8, 8);
            var wall = Rect.MinMaxRect(-6.35f, 0.1f, 3.55f, 4.55f);
            var shared = new Dictionary<(string, float), Material>();
            for (int i = 0; i < lights.Count; i++)
            {
                var light = lights[i];
                var pos = light.transform.position;
                var x = sx * pos.x;
                var y = sz * pos.z;
                void AddPool(PoolMap map, Mesh mesh)
                {
                    var key = (map.file, light.intensity);
                    if (!shared.TryGetValue(key, out var mat))
                    {
                        mat = VariantMaterial("Pool_" + shared.Count, "PoolDecal", PoolDir + map.file);
                        mat.SetColor("_PoolColor", LampColor * (map.peak * light.intensity));
                        mat.SetFloat("_Gain", 1f);
                        shared.Add(key, mat);
                        result.materials.Add(mat);
                    }
                    result.pools.Add(DecalObject(env, mesh, mat));
                    result.lightIndices.Add(i);
                }

                AddPool(maps.floor, DecalQuad("FloorPool" + i, new Vector2(x, y), maps.floor.half, i < 3 ? hall : extended,
                    (u, v) => B2U(u, v, floorTop + 0.02f)));
                var distance = WallY - 0.18f - y;
                if (distance >= 6f) continue;
                var profile = maps.walls.OrderBy(m => Mathf.Abs(m.dy - distance)).First();
                AddPool(profile, DecalQuad("WallPool" + i, new Vector2(x, pos.y), profile.half, wall,
                    (u, v) => B2U(u, 6.005f, v)));
            }

            var blob = VariantMaterial("Contact", "Blob", PoolDir + maps.blob.file);
            var quad = DecalQuad("Contact", Vector2.zero, 0.5f, new Rect(-0.5f, -0.5f, 1, 1), (u, v) => new Vector3(u, 0, v));
            foreach (var machine in machines)
            {
                var size = machine.transform.Find("X4_plinth").GetComponentInChildren<MeshFilter>(true).sharedMesh.bounds.size;
                var go = DecalObject(machine.transform, quad, blob);
                go.transform.localPosition = Vector3.up * (floorTop + 0.012f);
                go.transform.localScale = Vector3.one * (Mathf.Max(size.x, size.z) / 0.625f);
                result.blobs.Add(go);
            }
            Debug.Log("[X4Slice] floorTop=" + floorTop + " pools=" + result.pools.Count + " contacts=" + result.blobs.Count);
            return result;
        }
    }
}

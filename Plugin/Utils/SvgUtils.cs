using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DynamicMaps.Data;
using SvgTessellator = DynamicMaps.VectorGraphics.SvgTessellator;
using SvgTriangles = DynamicMaps.VectorGraphics.SvgTriangles;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace DynamicMaps.Utils;

/// <summary>
/// Map layer images. The game ships without Unity's SVG code, so the mod turns the SVG into triangles itself:
/// on a background thread at game start, the Unity mesh is made when a map is opened.
/// </summary>
public static class SvgUtils
{
    private static readonly ConcurrentDictionary<(string, int), Lazy<SvgTriangles>> Triangles = new();
    private static readonly Dictionary<(string, int, Vector2), Mesh> Meshes = [];

    /// <summary>Works through all map images in the background, so opening a map does not have to wait.</summary>
    public static void Precache(IEnumerable<MapDef> mapDefs)
    {
        var layers = mapDefs.SelectMany(map => map.Layers.Values).ToList();
        Task.Run(() =>
        {
            var started = DateTime.UtcNow;
            var ready = layers.Count(layer => GetTriangles(layer) != null);
            Plugin.Log.LogInfo($"Map images ready: {ready}/{layers.Count} in {(DateTime.UtcNow - started).TotalSeconds:F1}s");
        });
    }

    /// <summary>The layer image as a mesh of the given size, null when the image is unusable. Main thread only.</summary>
    public static Mesh GetMesh(MapLayerDef def, Vector2 size)
    {
        var key = (def.ImagePath, def.TesselationIndex, size);
        if (Meshes.TryGetValue(key, out var mesh) && mesh != null)
        {
            return mesh;
        }

        var triangles = GetTriangles(def);
        if (triangles == null)
        {
            return null;
        }

        return Meshes[key] = BuildMesh(def.ImagePath, triangles, size);
    }

    private static SvgTriangles GetTriangles(MapLayerDef def)
    {
        return Triangles.GetOrAdd((def.ImagePath, def.TesselationIndex), static key => new Lazy<SvgTriangles>(() => Load(key.Item1, key.Item2))).Value;
    }

    private static SvgTriangles Load(string imagePath, int firstPreset)
    {
        try
        {
            var triangles = SvgTessellator.Build(File.ReadAllText(Path.Combine(Plugin.Path, imagePath)), firstPreset);
            if (triangles == null)
            {
                Plugin.Log.LogError($"Map image {imagePath} has no viewBox or is too detailed");
            }

            return triangles;
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Map image {imagePath} could not be read: {e}");
            return null;
        }
    }

    private static Mesh BuildMesh(string name, SvgTriangles triangles, Vector2 size)
    {
        var count = triangles.X.Length;
        var vertices = new Vector3[count];
        var colors = new Color32[count];
        for (var i = 0; i < count; i++)
        {
            vertices[i] = new Vector3(triangles.X[i] * size.x, triangles.Y[i] * size.y, 0f);

            var color = triangles.Colors[i];
            colors[i] = new Color32((byte)color, (byte)(color >> 8), (byte)(color >> 16), (byte)(color >> 24));
        }

        // the mesh outlives scene changes and the garbage collector
        var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = new Il2CppStructArray<Vector3>(vertices);
        mesh.colors32 = new Il2CppStructArray<Color32>(colors);
        mesh.triangles = new Il2CppStructArray<int>(Array.ConvertAll(triangles.Indices, index => (int)index));
        mesh.RecalculateBounds();
        return mesh;
    }
}

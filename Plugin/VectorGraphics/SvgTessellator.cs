#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace DynamicMaps.VectorGraphics
{
    /// <summary>A finished map image: plain arrays, coordinates from -0.5 to 0.5 over the viewBox, y up.</summary>
    public sealed class SvgTriangles
    {
        public float[] X;
        public float[] Y;

        /// <summary>One vertex color as 0xAABBGGRR, the memory layout of a Color32.</summary>
        public uint[] Colors;
        public ushort[] Indices;

        /// <summary>Which detail preset fit under the vertex limit.</summary>
        public int Preset;
    }

    /// <summary>
    /// Turns SVG text into triangles. Managed code only, no game objects: safe on a background thread.
    /// </summary>
    public static class SvgTessellator
    {
        // Unity's UI mesh limit is 65000 vertices
        public const int MaxVertices = 65000;

        private static readonly Regex ViewBoxRegex = new(@"<svg[^>]*\sviewBox=""([^""]+)""", RegexOptions.Compiled);

        // from detailed to coarse; the first one that fits under the vertex limit is used
        private static readonly VectorUtils.TessellationOptions[] Presets =
        {
            new() { StepDistance = 1.5f, MaxCordDeviation = 0.2f, MaxTanAngleDeviation = 0.2f, SamplingStepSize = 0.04f },
            new() { StepDistance = 2f, MaxCordDeviation = 0.3f, MaxTanAngleDeviation = 0.25f, SamplingStepSize = 0.05f },
            new() { StepDistance = 4f, MaxCordDeviation = 0.4f, MaxTanAngleDeviation = 0.3f, SamplingStepSize = 0.06f },
            new() { StepDistance = 6f, MaxCordDeviation = 0.5f, MaxTanAngleDeviation = 0.4f, SamplingStepSize = 0.07f },
            new() { StepDistance = 8f, MaxCordDeviation = 0.6f, MaxTanAngleDeviation = 0.5f, SamplingStepSize = 0.08f },
        };

        // the clipping code keeps its stack in a static field
        private static readonly object Gate = new();

        /// <returns>null when the file has no usable viewBox or is too detailed even for the coarsest preset</returns>
        public static SvgTriangles Build(string svgText, int firstPreset)
        {
            if (!TryGetViewBox(svgText, out var viewBox))
            {
                return null;
            }

            lock (Gate)
            {
                using var reader = new StringReader(svgText);
                var info = SVGParser.ImportSVG(reader, ViewportOptions.OnlyApplyRootViewBox);

                for (var i = Math.Clamp(firstPreset, 0, Presets.Length - 1); i < Presets.Length; i++)
                {
                    var geometry = VectorUtils.TessellateScene(info.Scene, Presets[i], info.NodeOpacity);
                    if (CountVertices(geometry) > MaxVertices)
                    {
                        continue;
                    }

                    return Pack(geometry, viewBox, i);
                }
            }

            return null;
        }

        private static int CountVertices(List<VectorUtils.Geometry> geometry)
        {
            var count = 0;
            foreach (var part in geometry)
            {
                count += part.Vertices?.Length ?? 0;
            }

            return count;
        }

        private static SvgTriangles Pack(List<VectorUtils.Geometry> geometry, Rect viewBox, int preset)
        {
            VectorUtils.FillVertexChannels(geometry, 1f, false, out var vertices, out var indices, out _, out _, out _, true);

            var result = new SvgTriangles
            {
                X = new float[vertices.Count],
                Y = new float[vertices.Count],
                Colors = new uint[vertices.Count],
                Indices = indices.ToArray(),
                Preset = preset,
            };

            for (var i = 0; i < vertices.Count; i++)
            {
                // SVG y points down; parts outside the viewBox are pulled onto its edge
                result.X[i] = Math.Clamp((vertices[i].x - viewBox.x) / viewBox.width, 0f, 1f) - 0.5f;
                result.Y[i] = 0.5f - Math.Clamp((vertices[i].y - viewBox.y) / viewBox.height, 0f, 1f);
            }

            var next = 0;
            foreach (var part in geometry)
            {
                if (part.Fill is GradientFill gradient && gradient.Stops is { Length: > 0 })
                {
                    ShadeGradient(part, gradient, result.Colors, next);
                }
                else
                {
                    Array.Fill(result.Colors, ToColor32(part.Color), next, part.Vertices.Length);
                }

                next += part.Vertices.Length;
            }

            return result;
        }

        // Gradients are shaded per vertex instead of through a texture: the map stays one plain mesh.
        private static void ShadeGradient(VectorUtils.Geometry part, GradientFill gradient, uint[] colors, int start)
        {
            var uvs = VectorUtils.GenerateShapeUVs(part.Vertices, part.UnclippedBounds, part.FillTransform);
            for (var i = 0; i < uvs.Length; i++)
            {
                var u = gradient.Type == GradientFillType.Radial
                    ? VectorUtils.RadialAddress(new Vector2(uvs[i].x, 1f - uvs[i].y), gradient.RadialFocus)
                    : uvs[i].x;

                colors[start + i] = ToColor32(part.Color * VectorUtils.SampleGradient(gradient.Stops, Math.Clamp(u, 0f, 1f)));
            }
        }

        private static uint ToColor32(Color color) =>
            ToByte(color.r) | ToByte(color.g) << 8 | ToByte(color.b) << 16 | ToByte(color.a) << 24;

        private static uint ToByte(float channel) => (uint)MathF.Round(Math.Clamp(channel, 0f, 1f) * 255f);

        private static bool TryGetViewBox(string svgText, out Rect viewBox)
        {
            viewBox = default;

            var match = ViewBoxRegex.Match(svgText);
            if (!match.Success)
            {
                return false;
            }

            var parts = match.Groups[1].Value.Split([' ', '\t', '\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4)
            {
                return false;
            }

            var values = new float[4];
            for (var i = 0; i < 4; i++)
            {
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
                {
                    return false;
                }
            }

            viewBox = new Rect(values[0], values[1], values[2], values[3]);
            return viewBox.width > 0f && viewBox.height > 0f;
        }
    }
}

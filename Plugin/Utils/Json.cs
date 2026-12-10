using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;

namespace DynamicMaps.Utils
{
    /// <summary>Reading and writing the map files: comments and trailing commas allowed, names in any case.</summary>
    internal static class Json
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new Vector2Converter(), new Vector3Converter(), new ColorConverter() },
        };

        public static T Read<T>(string text) => JsonSerializer.Deserialize<T>(text, Options);
        public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

        // { "x": 1, "y": 2 } with the names listed in "names"; missing ones keep the default
        private static void ReadNumbers(ref Utf8JsonReader reader, string names, scoped Span<float> values)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"expected an object with {names}");
            }

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString();
                reader.Read();

                var index = name is { Length: 1 } ? names.IndexOf(char.ToLowerInvariant(name[0])) : -1;
                if (index >= 0)
                {
                    values[index] = reader.GetSingle();
                }
                else
                {
                    reader.Skip();
                }
            }
        }

        private static void WriteNumbers(Utf8JsonWriter writer, string names, ReadOnlySpan<float> values)
        {
            writer.WriteStartObject();
            for (var i = 0; i < names.Length; i++)
            {
                writer.WriteNumber(names.AsSpan(i, 1), values[i]);
            }

            writer.WriteEndObject();
        }

        private sealed class Vector2Converter : JsonConverter<Vector2>
        {
            public override Vector2 Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            {
                Span<float> v = stackalloc float[2];
                v.Clear();
                ReadNumbers(ref reader, "xy", v);
                return new Vector2(v[0], v[1]);
            }

            public override void Write(Utf8JsonWriter writer, Vector2 value, JsonSerializerOptions options) =>
                WriteNumbers(writer, "xy", [value.x, value.y]);
        }

        private sealed class Vector3Converter : JsonConverter<Vector3>
        {
            public override Vector3 Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            {
                Span<float> v = stackalloc float[3];
                v.Clear();
                ReadNumbers(ref reader, "xyz", v);
                return new Vector3(v[0], v[1], v[2]);
            }

            public override void Write(Utf8JsonWriter writer, Vector3 value, JsonSerializerOptions options) =>
                WriteNumbers(writer, "xyz", [value.x, value.y, value.z]);
        }

        private sealed class ColorConverter : JsonConverter<Color>
        {
            public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            {
                Span<float> v = stackalloc float[4] { 0f, 0f, 0f, 1f };
                ReadNumbers(ref reader, "rgba", v);
                return new Color(v[0], v[1], v[2], v[3]);
            }

            public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
                WriteNumbers(writer, "rgba", [value.r, value.g, value.b, value.a]);
        }
    }
}

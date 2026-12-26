using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Materiales compartidos por color y patrón. Compartirlos es lo que permite a URP agrupar el dibujo.
    /// Las texturas se generan por código: son originales y no pesan en el APK.
    /// </summary>
    public static class MaterialLibrary
    {
        private const int TextureSize = 256;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            Materials.Clear();
            Textures.Clear();
        }

        public static Material Get(MaterialDefinition def)
        {
            return Get(def.color, def.pattern, def.emission);
        }

        public static Material Get(string hex, string pattern, float emission)
        {
            string key = hex + "|" + pattern + "|" + emission;
            Material material;
            if (Materials.TryGetValue(key, out material) && material != null) return material;

            Material source = Resources.Load<Material>(emission > 0f ? "Materiales/Emisivo" : "Materiales/Base");
            if (source == null)
                throw new System.InvalidOperationException("Faltan los materiales base. Usa el menú Mystery Hunt > Configurar proyecto.");

            Color color = GameContent.ToColor(hex);
            material = new Material(source);
            material.name = key;
            material.SetColor(BaseColorId, color);
            if (emission > 0f) material.SetColor(EmissionId, color * emission);

            Texture2D texture = GetTexture(pattern);
            if (texture != null)
            {
                material.SetTexture(BaseMapId, texture);
                material.SetTextureScale(BaseMapId, TextureScale(pattern));
            }

            Materials[key] = material;
            return material;
        }

        // Las UV están en metros: la escala dice cuántas texturas caben en un metro.
        private static Vector2 TextureScale(string pattern)
        {
            switch (pattern)
            {
                case "losa": return new Vector2(1f / 6f, 1f / 6f);
                case "tabla": return new Vector2(1f / 4f, 1f / 2f);
                case "ladrillo": return new Vector2(1f / 2.48f, 1f / 2.24f);
                default: return Vector2.one;
            }
        }

        private static Texture2D GetTexture(string pattern)
        {
            if (pattern != "losa" && pattern != "tabla" && pattern != "ladrillo") return null;

            Texture2D texture;
            if (Textures.TryGetValue(pattern, out texture) && texture != null) return texture;

            Color32[] pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float shade = Mathf.Clamp01(Shade(pattern, (float)x / TextureSize, (float)y / TextureSize));
                    byte value = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * TextureSize + x] = new Color32(value, value, value, 255);
                }
            }

            texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true);
            texture.name = "MH_" + pattern;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            Textures[pattern] = texture;
            return texture;
        }

        private static float Shade(string pattern, float u, float v)
        {
            if (pattern == "losa")
            {
                float gx = u * 4f;
                float gy = v * 4f;
                bool joint = Mathf.Repeat(gx, 1f) < 0.025f || Mathf.Repeat(gy, 1f) < 0.025f;
                float tone = 0.88f + 0.12f * Hash(Mathf.FloorToInt(gx), Mathf.FloorToInt(gy));
                return joint ? tone * 0.8f : tone;
            }

            if (pattern == "tabla")
            {
                float gy = v * 8f;
                int row = Mathf.FloorToInt(gy);
                float gx = Mathf.Repeat(u * 2f + Hash(row, 3), 2f);
                float tone = 0.86f + 0.14f * Hash(row, Mathf.FloorToInt(gx) + 11);
                return Mathf.Repeat(gy, 1f) < 0.07f ? tone * 0.72f : tone;
            }

            float by = v * 8f;
            int course = Mathf.FloorToInt(by);
            float bx = Mathf.Repeat(u * 4f + (course % 2) * 0.5f, 4f);
            bool mortar = Mathf.Repeat(bx, 1f) < 0.045f || Mathf.Repeat(by, 1f) < 0.1f;
            float brick = 0.84f + 0.16f * Hash(Mathf.FloorToInt(bx), course + 29);
            return mortar ? brick * 0.76f : brick;
        }

        private static float Hash(int x, int y)
        {
            return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f);
        }
    }
}

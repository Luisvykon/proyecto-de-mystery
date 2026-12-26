using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Colores, formas y fábrica de elementos de interfaz. Todas las pantallas futuras salen de aquí.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color32(20, 32, 58, 255);
        public static readonly Color Cream = new Color32(247, 240, 223, 255);
        public static readonly Color Mustard = new Color32(242, 179, 61, 255);
        public static readonly Color Mint = new Color32(95, 211, 198, 255);
        public static readonly Color Brick = new Color32(217, 88, 63, 255);

        private static Sprite disc;
        private static Sprite ring;
        private static Sprite panel;
        private static Font font;

        public static Sprite Disc { get { return disc != null ? disc : (disc = Radial("Disco", 0f)); } }
        public static Sprite Ring { get { return ring != null ? ring : (ring = Radial("Aro", 0.93f)); } }
        public static Sprite Panel { get { return panel != null ? panel : (panel = Rounded("Panel", 64, 20f)); } }

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("Fonts/BricolageGrotesque-Bold");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Coloca un elemento anclado a una esquina o borde; anchor también define el pivote.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            Image image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sprite == Panel ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Text CreateText(string name, Transform parent, int size, Color color, TextAnchor anchor)
        {
            Text text = Rect(name, parent).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite Radial(string name, float inner)
        {
            const int size = 256;
            float half = size * 0.5f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(half - 1f - d);
                    if (inner > 0f) alpha *= Mathf.Clamp01(d - half * inner);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            return ToSprite(name, size, pixels, Vector4.zero);
        }

        private static Sprite Rounded(string name, int size, float radius)
        {
            float half = size * 0.5f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - (half - radius));
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            return ToSprite(name, size, pixels, Vector4.one * (radius + 2f));
        }

        private static Sprite ToSprite(string name, int size, Color32[] pixels, Vector4 border)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }
    }
}

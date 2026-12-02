using UnityEngine;
using UnityEditor;
using System.IO;

namespace Alchemia.Data.Editor
{
    /// <summary>
    /// Procedural placeholder icons: one silhouette + color per chain, tier drawn as a big numeral.
    /// Shapes are drawn with signed distance functions (SDF): negative = inside, positive = outside,
    /// which gives anti-aliased edges and outlines for free.
    /// </summary>
    public static class PlaceholderSpriteGenerator
    {
        // Written to TextureImporter.userData so "Regenerate" only ever overwrites our own output,
        // never real art that was dropped in later.
        public const string PlaceholderMarker = "alchemia-placeholder";

        private const int TextureSize = 128;
        private const float OutlineWidth = 5f;
        private const int DigitCell = 8;            // pixel size of one cell of the 3x5 digit font
        private static readonly Color DigitOutline = new Color(0.12f, 0.1f, 0.14f, 1f);

        private enum Shape { Circle, Flask, Leaf, Bottle, Gem }

        public static bool IsPlaceholder(Sprite sprite)
        {
            if (sprite == null) return false;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
            return importer != null && importer.userData == PlaceholderMarker;
        }

        public static Sprite CreateSprite(string chainId, int tier, string savePath)
        {
            Shape shape = ShapeForChain(chainId);
            Color fill = ColorForChain(chainId);
            Color outline = Color.Lerp(fill, Color.black, 0.55f);

            var pixels = new Color[TextureSize * TextureSize];
            for (int py = 0; py < TextureSize; py++)
            for (int px = 0; px < TextureSize; px++)
            {
                // Sample at the pixel center, y up, origin at the texture center.
                Vector2 p = new Vector2(px + 0.5f - TextureSize / 2f, py + 0.5f - TextureSize / 2f);
                float d = ShapeDistance(shape, p);

                float coverage = Mathf.Clamp01(0.5f - d);                    // AA outer edge
                float fillAmount = Mathf.Clamp01(0.5f - (d + OutlineWidth));  // AA inner edge of outline

                // Light top-left highlight so the shape doesn't read as a flat disc.
                Color body = Color.Lerp(fill, Color.white, Mathf.Clamp01((p.y - p.x) / TextureSize) * 0.25f);
                Color c = Color.Lerp(outline, body, fillAmount);
                c.a = coverage;
                pixels[py * TextureSize + px] = c;
            }

            DrawNumber(pixels, tier, LabelCenter(shape));
            return SaveAsSprite(pixels, savePath);
        }

        /// <summary>Gold coin for the HUD: rim, inner ring, top-left highlight.</summary>
        public static Sprite CreateCoinIcon(string savePath)
        {
            Color gold = Color.HSVToRGB(45f / 360f, 0.75f, 0.98f);
            Color rim = Color.Lerp(gold, Color.black, 0.45f);
            Color ring = Color.Lerp(gold, Color.black, 0.25f);

            var pixels = new Color[TextureSize * TextureSize];
            for (int py = 0; py < TextureSize; py++)
            for (int px = 0; px < TextureSize; px++)
            {
                Vector2 p = new Vector2(px + 0.5f - TextureSize / 2f, py + 0.5f - TextureSize / 2f);
                float d = Circle(p, Vector2.zero, 0.44f * S);
                float coverage = Mathf.Clamp01(0.5f - d);
                float inside = Mathf.Clamp01(0.5f - (d + OutlineWidth));

                // Thin engraved ring at ~70% radius.
                float ringDist = Mathf.Abs(Circle(p, Vector2.zero, 0.3f * S));
                float ringAmount = Mathf.Clamp01(2.5f - ringDist);

                Color body = Color.Lerp(gold, Color.white, Mathf.Clamp01((p.y - p.x) / TextureSize) * 0.35f);
                body = Color.Lerp(body, ring, ringAmount);
                Color c = Color.Lerp(rim, body, inside);
                c.a = coverage;
                pixels[py * TextureSize + px] = c;
            }

            return SaveAsSprite(pixels, savePath);
        }

        private static Sprite SaveAsSprite(Color[] pixels, string savePath)
        {
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();

            File.WriteAllBytes(savePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(savePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(savePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.userData = PlaceholderMarker;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(savePath);
        }

        // ---------- Chain styling ----------

        private static Shape ShapeForChain(string chainId)
        {
            switch (chainId)
            {
                case "potion":  return Shape.Flask;
                case "herb":    return Shape.Leaf;
                case "bottle":  return Shape.Bottle;
                case "crystal": return Shape.Gem;
                default:        return Shape.Circle;
            }
        }

        private static Color ColorForChain(string chainId)
        {
            float hue;
            switch (chainId)
            {
                case "potion":  hue = 285f; break; // purple
                case "herb":    hue = 115f; break; // green
                case "bottle":  hue = 200f; break; // blue
                case "crystal": hue = 40f;  break; // amber
                default:        hue = Fnv1aHash(chainId) % 360; break; // new chains still get a stable color
            }
            return Color.HSVToRGB(hue / 360f, 0.6f, 0.92f);
        }

        // Manual stable hash. string.GetHashCode() isn't guaranteed
        // consistent across runs/processes, and we need reproducible colors.
        private static uint Fnv1aHash(string s)
        {
            uint hash = 2166136261;
            foreach (char c in s)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return hash;
        }

        // ---------- Shapes (all sizes in pixels, relative to texture center) ----------

        private const float S = TextureSize;

        private static float ShapeDistance(Shape shape, Vector2 p)
        {
            switch (shape)
            {
                case Shape.Flask:
                    // Round body + short neck + rim.
                    return Mathf.Min(
                        Circle(p, new Vector2(0, -0.1f * S), 0.34f * S),
                        Mathf.Min(
                            RoundedBox(p, new Vector2(0, 0.27f * S), new Vector2(0.09f * S, 0.12f * S), 0.02f * S),
                            RoundedBox(p, new Vector2(0, 0.38f * S), new Vector2(0.14f * S, 0.04f * S), 0.03f * S)));

                case Shape.Leaf:
                    // Vesica (intersection of two circles), tilted.
                    Vector2 q = Rotate(p, -30f);
                    return Mathf.Max(
                        Circle(q, new Vector2(-0.17f * S, 0), 0.46f * S),
                        Circle(q, new Vector2(0.17f * S, 0), 0.46f * S));

                case Shape.Bottle:
                    // Tall rounded body + narrow neck + cork.
                    return Mathf.Min(
                        RoundedBox(p, new Vector2(0, -0.12f * S), new Vector2(0.24f * S, 0.3f * S), 0.08f * S),
                        Mathf.Min(
                            RoundedBox(p, new Vector2(0, 0.25f * S), new Vector2(0.09f * S, 0.12f * S), 0.02f * S),
                            RoundedBox(p, new Vector2(0, 0.39f * S), new Vector2(0.11f * S, 0.05f * S), 0.02f * S)));

                case Shape.Gem:
                    return Rhombus(p, new Vector2(0.34f * S, 0.44f * S));

                default:
                    return Circle(p, Vector2.zero, 0.42f * S);
            }
        }

        // Where the tier numeral sits (center of the shape's body).
        private static Vector2 LabelCenter(Shape shape)
        {
            switch (shape)
            {
                case Shape.Flask:  return new Vector2(0, -0.1f * S);
                case Shape.Bottle: return new Vector2(0, -0.12f * S);
                default:           return Vector2.zero;
            }
        }

        private static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        private static float RoundedBox(Vector2 p, Vector2 c, Vector2 halfSize, float radius)
        {
            Vector2 d = p - c;
            Vector2 q = new Vector2(Mathf.Abs(d.x), Mathf.Abs(d.y)) - halfSize + Vector2.one * radius;
            Vector2 outside = Vector2.Max(q, Vector2.zero);
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        // Exact rhombus SDF (Inigo Quilez). b = half extents.
        private static float Rhombus(Vector2 p, Vector2 b)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            Vector2 k = b - 2f * p;
            float h = Mathf.Clamp((k.x * b.x - k.y * b.y) / Vector2.Dot(b, b), -1f, 1f);
            float d = (p - 0.5f * new Vector2(b.x * (1f - h), b.y * (1f + h))).magnitude;
            return d * Mathf.Sign(p.x * b.y + p.y * b.x - b.x * b.y);
        }

        private static Vector2 Rotate(Vector2 p, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(r), sin = Mathf.Sin(r);
            return new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
        }

        // ---------- Tier numeral (3x5 bitmap font) ----------

        // Each digit is 5 rows (top to bottom) of 3 bits.
        private static readonly int[][] Digits =
        {
            new[] { 7, 5, 5, 5, 7 }, // 0
            new[] { 2, 6, 2, 2, 7 }, // 1
            new[] { 7, 1, 7, 4, 7 }, // 2
            new[] { 7, 1, 7, 1, 7 }, // 3
            new[] { 5, 5, 7, 1, 1 }, // 4
            new[] { 7, 4, 7, 1, 7 }, // 5
            new[] { 7, 4, 7, 5, 7 }, // 6
            new[] { 7, 1, 2, 2, 2 }, // 7
            new[] { 7, 5, 7, 5, 7 }, // 8
            new[] { 7, 5, 7, 1, 7 }, // 9
        };

        private static void DrawNumber(Color[] pixels, int value, Vector2 center)
        {
            string text = Mathf.Max(0, value).ToString();
            const int gap = DigitCell;  // one cell between digits
            int width = text.Length * 3 * DigitCell + (text.Length - 1) * gap;
            int height = 5 * DigitCell;

            int left = Mathf.RoundToInt(TextureSize / 2f + center.x - width / 2f);
            int top = Mathf.RoundToInt(TextureSize / 2f + center.y + height / 2f);

            // Two passes: dark outline (each cell grown by 3px), then the white glyph on top.
            for (int pass = 0; pass < 2; pass++)
            {
                int grow = pass == 0 ? 3 : 0;
                Color color = pass == 0 ? DigitOutline : Color.white;

                for (int i = 0; i < text.Length; i++)
                {
                    int[] rows = Digits[text[i] - '0'];
                    int digitLeft = left + i * (3 * DigitCell + gap);

                    for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        if ((rows[row] & (4 >> col)) == 0) continue;
                        int x0 = digitLeft + col * DigitCell;
                        int y1 = top - row * DigitCell;  // texture y goes up, rows go down
                        FillRect(pixels, x0 - grow, y1 - DigitCell - grow, x0 + DigitCell + grow, y1 + grow, color);
                    }
                }
            }
        }

        private static void FillRect(Color[] pixels, int xMin, int yMin, int xMax, int yMax, Color color)
        {
            for (int y = Mathf.Max(0, yMin); y < Mathf.Min(TextureSize, yMax); y++)
            for (int x = Mathf.Max(0, xMin); x < Mathf.Min(TextureSize, xMax); x++)
                pixels[y * TextureSize + x] = color;
        }
    }
}

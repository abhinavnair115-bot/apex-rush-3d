using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Generates all albedo, bump/normal, metallic/roughness, and emissive maps
    /// procedurally in C# (zero external PNG assets required).
    /// </summary>
    public static class ProceduralTextures
    {
        public static Texture2D CreateAsphaltAlbedo(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float grain = Mathf.PerlinNoise(u * 64f, v * 64f) * 0.14f - 0.07f;
                    float macro = Mathf.PerlinNoise(u * 10f, v * 10f) * 0.08f - 0.04f;
                    // Tire rubber wear bands along the dual racing lines
                    float wear = Mathf.Exp(-Mathf.Pow((u - 0.25f) * 8.5f, 2f)) +
                                 Mathf.Exp(-Mathf.Pow((u - 0.75f) * 8.5f, 2f));
                    float b = Mathf.Clamp01(0.18f + grain + macro - wear * 0.045f);
                    pixels[y * size + x] = new Color(b, b * 1.02f, b * 1.08f, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CreateNormalFromHeight(Texture2D source, float strength = 2.5f)
        {
            int w = source.width, h = source.height;
            var normal = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
            normal.wrapMode = TextureWrapMode.Repeat;
            var dst = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float l = source.GetPixel((x - 1 + w) % w, y).grayscale;
                    float r = source.GetPixel((x + 1) % w, y).grayscale;
                    float d = source.GetPixel(x, (y - 1 + h) % h).grayscale;
                    float u = source.GetPixel(x, (y + 1) % h).grayscale;
                    Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    dst[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            normal.SetPixels(dst);
            normal.Apply(true);
            return normal;
        }

        public static Texture2D CreateGrassAlbedo(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Mathf.PerlinNoise(u * 12f, v * 12f) * 0.55f +
                              Mathf.PerlinNoise(u * 36f, v * 36f) * 0.30f +
                              Mathf.PerlinNoise(u * 80f, v * 80f) * 0.15f;
                    pixels[y * size + x] = Color.Lerp(new Color(0.16f, 0.34f, 0.15f), new Color(0.30f, 0.52f, 0.24f), n);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CreateCurbAlbedo(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                bool red = (y / (size / 4)) % 2 == 0;
                for (int x = 0; x < size; x++)
                {
                    float scuff = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.14f - 0.07f;
                    Color c = red ? new Color(0.88f, 0.18f, 0.14f) : new Color(0.95f, 0.94f, 0.90f);
                    pixels[y * size + x] = new Color(Mathf.Clamp01(c.r + scuff), Mathf.Clamp01(c.g + scuff), Mathf.Clamp01(c.b + scuff), 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CreateRockAlbedo(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float strata = Mathf.Sin(v * 28f + Mathf.PerlinNoise(u * 8f, v * 8f) * 4f) * 0.10f;
                    float rough = Mathf.PerlinNoise(u * 24f, v * 24f) * 0.24f;
                    float g = Mathf.Clamp01(0.30f + strata + rough);
                    pixels[y * size + x] = new Color(g * 0.95f, g * 0.98f, g * 1.06f, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        /// <summary>
        /// Dedicated emissive LED scan-strip map for boost pads, beacons, gantry lights & taillights.
        /// </summary>
        public static Texture2D CreateEmissiveMap(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float band = (y % 16) / 16f;
                float glow = (band > 0.15f && band < 0.72f) ? 1f : 0.12f;
                for (int x = 0; x < size; x++)
                {
                    bool baffle = (x % 24) < 3;
                    float m = baffle ? 0.35f : glow;
                    pixels[y * size + x] = new Color(m, m, m, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }
    }
}

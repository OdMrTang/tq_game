using System.Collections.Generic;
using UnityEngine;

public static class SoloBilliardsTheme
{
    public static readonly Color BgTop = new(0.07f, 0.08f, 0.1f, 1f);
    public static readonly Color BgBottom = new(0.02f, 0.02f, 0.03f, 1f);
    public static readonly Color Panel = new(0.08f, 0.09f, 0.1f, 0.92f);
    public static readonly Color PanelSoft = new(0.12f, 0.13f, 0.15f, 0.88f);
    public static readonly Color PanelGlass = new(0.08f, 0.08f, 0.09f, 0.68f);
    public static readonly Color Gold = new(0.9f, 0.74f, 0.34f, 1f);
    public static readonly Color GoldDeep = new(0.58f, 0.39f, 0.08f, 1f);
    public static readonly Color GoldGlow = new(1f, 0.89f, 0.42f, 0.24f);
    public static readonly Color Green = new(0.12f, 0.46f, 0.24f, 1f);
    public static readonly Color GreenBright = new(0.33f, 0.77f, 0.28f, 1f);
    public static readonly Color Blue = new(0.19f, 0.41f, 0.77f, 1f);
    public static readonly Color Purple = new(0.36f, 0.21f, 0.54f, 1f);
    public static readonly Color Orange = new(0.79f, 0.48f, 0.1f, 1f);
    public static readonly Color Danger = new(0.76f, 0.19f, 0.14f, 1f);
    public static readonly Color Text = new(0.98f, 0.96f, 0.92f, 1f);
    public static readonly Color TextMuted = new(0.74f, 0.72f, 0.68f, 1f);
    public static readonly Color Divider = new(1f, 0.84f, 0.42f, 0.2f);

    private static Font cachedFont;
    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    private static Texture2D whiteTexture;
    private static Texture2D feltTexture;
    private static Texture2D woodTexture;
    private static Texture2D darkNoiseTexture;
    private static readonly Dictionary<string, Sprite> ballSprites = new();

    public static Font GetFont()
    {
        if (cachedFont == null)
        {
            cachedFont = Resources.Load<Font>("Fonts/ArialUnicode");
            if (cachedFont == null)
            {
                cachedFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Arial Unicode MS", "PingFang SC", "STHeiti Medium", "Helvetica" },
                    32);
            }
        }

        return cachedFont;
    }

    public static Sprite GetRoundedSprite()
    {
        if (roundedSprite == null)
        {
            roundedSprite = CreateRoundedSprite(128, 128, 26f);
        }

        return roundedSprite;
    }

    public static Sprite GetCircleSprite()
    {
        if (circleSprite == null)
        {
            circleSprite = CreateCircleSprite(128);
        }

        return circleSprite;
    }

    public static Texture2D GetWhiteTexture()
    {
        if (whiteTexture == null)
        {
            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var colors = new Color[4];
            for (int index = 0; index < colors.Length; index++)
            {
                colors[index] = Color.white;
            }

            whiteTexture.SetPixels(colors);
            whiteTexture.Apply();
        }

        return whiteTexture;
    }

    public static Texture2D GetFeltTexture()
    {
        if (feltTexture == null)
        {
            feltTexture = CreateNoiseTexture(128, 128, new Color(0.08f, 0.4f, 0.22f, 1f), new Color(0.04f, 0.22f, 0.12f, 1f), 0.18f);
        }

        return feltTexture;
    }

    public static Texture2D GetWoodTexture()
    {
        if (woodTexture == null)
        {
            woodTexture = CreateWoodGrainTexture(160, 160);
        }

        return woodTexture;
    }

    public static Texture2D GetDarkNoiseTexture()
    {
        if (darkNoiseTexture == null)
        {
            darkNoiseTexture = CreateNoiseTexture(96, 96, new Color(0.14f, 0.14f, 0.16f, 1f), new Color(0.05f, 0.05f, 0.06f, 1f), 0.1f);
        }

        return darkNoiseTexture;
    }

    public static Sprite GetBallSprite(int number)
    {
        var key = number.ToString();
        if (ballSprites.TryGetValue(key, out var sprite))
        {
            return sprite;
        }

        var ballColor = GetBallColor(number);
        sprite = CreateBallSprite(number, ballColor, number > 8 && number < 16);
        ballSprites[key] = sprite;
        return sprite;
    }

    public static Color GetBallColor(int number)
    {
        return number switch
        {
            1 or 9 => new Color(0.96f, 0.8f, 0.25f, 1f),
            2 or 10 => new Color(0.17f, 0.38f, 0.82f, 1f),
            3 or 11 => new Color(0.8f, 0.18f, 0.17f, 1f),
            4 or 12 => new Color(0.49f, 0.22f, 0.72f, 1f),
            5 or 13 => new Color(0.95f, 0.51f, 0.13f, 1f),
            6 or 14 => new Color(0.14f, 0.55f, 0.28f, 1f),
            7 or 15 => new Color(0.53f, 0.15f, 0.11f, 1f),
            8 => new Color(0.08f, 0.08f, 0.08f, 1f),
            _ => Color.white,
        };
    }

    private static Sprite CreateRoundedSprite(int width, int height, float radius)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(radius - x, 0f, x - (width - 1 - radius));
                float dy = Mathf.Max(radius - y, 0f, y - (height - 1 - radius));
                float alpha = dx * dx + dy * dy <= radius * radius ? 1f : 0f;
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, Vector4.zero, false);
    }

    private static Sprite CreateCircleSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        var pixels = new Color[size * size];
        float radius = size * 0.48f;
        var center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(1f - Mathf.InverseLerp(radius - 2f, radius + 1f, dist));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Texture2D CreateNoiseTexture(int width, int height, Color baseA, Color baseB, float variance)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float blend = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                float noise = Mathf.PerlinNoise((x + 87f) * 0.21f, (y + 13f) * 0.21f) - 0.5f;
                var color = Color.Lerp(baseA, baseB, blend);
                color += new Color(noise, noise, noise, 0f) * variance;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return texture;
    }

    private static Texture2D CreateWoodGrainTexture(int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.05f, y * 0.4f);
                float wave = Mathf.Sin((x + grain * 24f) * 0.14f) * 0.5f + 0.5f;
                var light = new Color(0.6f, 0.32f, 0.14f, 1f);
                var dark = new Color(0.29f, 0.15f, 0.07f, 1f);
                texture.SetPixel(x, y, Color.Lerp(light, dark, wave * 0.7f));
            }
        }

        texture.Apply();
        return texture;
    }

    private static Sprite CreateBallSprite(int number, Color ballColor, bool striped)
    {
        const int size = 192;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        var center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new(x, y);
                float dist = Vector2.Distance(point, center);
                if (dist > radius)
                {
                    texture.SetPixel(x, y, Color.clear);
                    continue;
                }

                Vector2 uv = (point - center) / radius;
                float shade = 1f - Mathf.Clamp01(uv.magnitude) * 0.28f;
                var baseColor = Color.white;

                if (striped)
                {
                    baseColor = Mathf.Abs(uv.y) < 0.3f ? ballColor : Color.white;
                }
                else if (number == 8)
                {
                    baseColor = ballColor;
                }
                else if (number == 0)
                {
                    baseColor = Color.white;
                }
                else
                {
                    baseColor = ballColor;
                }

                var highlight = Vector2.Distance(point, new Vector2(size * 0.36f, size * 0.7f));
                float highlightValue = Mathf.Clamp01(1f - highlight / (radius * 0.95f)) * 0.28f;
                var color = Color.Lerp(baseColor, Color.white, highlightValue) * shade;

                if (Vector2.Distance(point, center) < radius * 0.26f && number != 0)
                {
                    color = Color.Lerp(color, Color.white, 0.92f);
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

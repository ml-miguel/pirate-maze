using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Иконки интерфейса, нарисованные кодом: без внешних ассетов и без
    /// зависимости от шрифтов. Пока это простые фигуры, но они уже читаются
    /// на телефоне и легко заменяются на нормальный арт.
    /// </summary>
    public static class UiIcons
    {
        private const int Size = 64;

        private static Texture2D _coin;
        private static Texture2D _map;
        private static Texture2D _ship;

        public static Texture2D Coin
        {
            get
            {
                if (_coin == null) _coin = Resources.Load<Texture2D>("Icons/coin");
                if (_coin == null) _coin = BuildCoin();
                return _coin;
            }
        }

        public static Texture2D Map
        {
            get
            {
                if (_map == null) _map = Resources.Load<Texture2D>("Icons/map");
                if (_map == null) _map = BuildMap();
                return _map;
            }
        }

        public static Texture2D Ship
        {
            get
            {
                if (_ship == null) _ship = Resources.Load<Texture2D>("Icons/ship");
                if (_ship == null) _ship = BuildShip();
                return _ship;
            }
        }

        private static Texture2D BuildCoin()
        {
            Color32[] px = Blank();
            Color32 gold = new Color32(226, 170, 56, 255);
            Color32 light = new Color32(247, 208, 105, 255);
            Color32 dark = new Color32(168, 116, 30, 255);

            Disc(px, 32f, 32f, 27f, dark);
            Disc(px, 32f, 32f, 24f, gold);
            Disc(px, 32f, 32f, 15f, light);
            Disc(px, 32f, 32f, 9f, gold);

            return Build(px);
        }

        private static Texture2D BuildMap()
        {
            Color32[] px = Blank();
            Color32 paper = new Color32(226, 206, 158, 255);
            Color32 edge = new Color32(148, 116, 72, 255);
            Color32 red = new Color32(178, 52, 40, 255);

            Rect(px, 6f, 14f, 58f, 50f, edge);
            Rect(px, 9f, 17f, 55f, 47f, paper);

            Line(px, new Vector2(20f, 24f), new Vector2(32f, 38f), 3.5f, red);
            Line(px, new Vector2(32f, 24f), new Vector2(20f, 38f), 3.5f, red);

            Line(px, new Vector2(40f, 22f), new Vector2(52f, 22f), 2.5f, edge);
            Line(px, new Vector2(40f, 30f), new Vector2(52f, 30f), 2.5f, edge);
            Line(px, new Vector2(40f, 38f), new Vector2(48f, 38f), 2.5f, edge);

            return Build(px);
        }

        private static Texture2D BuildShip()
        {
            Color32[] px = Blank();
            Color32 hull = new Color32(120, 78, 48, 255);
            Color32 sail = new Color32(240, 236, 222, 255);
            Color32 mast = new Color32(90, 60, 38, 255);

            Tri(px, new Vector2(8f, 44f), new Vector2(56f, 44f), new Vector2(44f, 58f), hull);
            Rect(px, 30f, 14f, 34f, 44f, mast);
            Tri(px, new Vector2(34f, 16f), new Vector2(34f, 40f), new Vector2(54f, 40f), sail);

            return Build(px);
        }

        private static Color32[] Blank()
        {
            return new Color32[Size * Size];
        }

        private static Texture2D Build(Color32[] pixels)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply();

            return texture;
        }

        private static void Disc(Color32[] pixels, float cx, float cy, float radius, Color32 color)
        {
            float r2 = radius * radius;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;

                    if (dx * dx + dy * dy <= r2) pixels[y * Size + x] = color;
                }
            }
        }

        private static void Rect(Color32[] pixels, float x0, float y0, float x1, float y1, Color32 color)
        {
            int left = Mathf.Max(0, Mathf.RoundToInt(x0));
            int right = Mathf.Min(Size - 1, Mathf.RoundToInt(x1));
            int bottom = Mathf.Max(0, Mathf.RoundToInt(y0));
            int top = Mathf.Min(Size - 1, Mathf.RoundToInt(y1));

            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    pixels[y * Size + x] = color;
                }
            }
        }

        private static void Tri(Color32[] pixels, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
            float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
            float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));

            int left = Mathf.Max(0, Mathf.FloorToInt(minX));
            int right = Mathf.Min(Size - 1, Mathf.CeilToInt(maxX));
            int bottom = Mathf.Max(0, Mathf.FloorToInt(minY));
            int top = Mathf.Min(Size - 1, Mathf.CeilToInt(maxY));

            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    bool inside = SameSide(a, b, c, p) && SameSide(b, c, a, p) && SameSide(c, a, b, p);
                    if (inside) pixels[y * Size + x] = color;
                }
            }
        }

        private static bool SameSide(Vector2 a, Vector2 b, Vector2 c, Vector2 p)
        {
            float cross1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float cross2 = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

            return cross1 * cross2 >= 0f;
        }

        private static void Line(Color32[] pixels, Vector2 a, Vector2 b, float width, Color32 color)
        {
            float half = width * 0.5f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float distance = DistanceToSegment(p, a, b);

                    if (distance <= half) pixels[y * Size + x] = color;
                }
            }
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;

            if (lengthSquared < 0.0001f) return (p - a).magnitude;

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
            Vector2 projection = a + ab * t;

            return (p - projection).magnitude;
        }
    }
}


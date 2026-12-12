using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

public enum TileType
{
    Grass,
    Dirt,
    Water,
    Tree,
    Soil,     // земля огорода, которую можно вскопать
    Cauldron  // котёл знахаря
}

public class World
{
    public const int TileSize = 16;

    public readonly int Width;   // в тайлах
    public readonly int Height;  // в тайлах
    private readonly TileType[,] _tiles;

    public int PixelWidth => Width * TileSize;
    public int PixelHeight => Height * TileSize;
    public Vector2 PlayerStart { get; }

    public World(int width, int height)
    {
        Width = width;
        Height = height;
        _tiles = new TileType[width, height];

        Generate();
        PlayerStart = new Vector2(30 * TileSize, 22 * TileSize);
    }

    // Временная карта, собранная кодом. Позже заменим её картой из Tiled.
    private void Generate()
    {
        var rng = new Random(42); // фиксированное зерно: карта всегда одинаковая

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var tile = TileType.Grass;

                if (y < 6) tile = TileType.Tree;                                   // тёмный лес сверху
                else if (y == 6 && rng.Next(3) == 0) tile = TileType.Tree;         // рваная опушка
                else if (x == 0 || x == Width - 1 || y == Height - 1) tile = TileType.Tree; // край карты

                _tiles[x, y] = tile;
            }
        }

        // Тропа в лес (пока тупик)
        for (int y = 1; y <= 6; y++)
            for (int x = 30; x <= 31; x++)
                _tiles[x, y] = TileType.Dirt;

        // Огород знахаря
        for (int x = 22; x <= 27; x++)
            for (int y = 21; y <= 24; y++)
                _tiles[x, y] = TileType.Soil;

        // Котёл рядом с огородом
        _tiles[32, 20] = TileType.Cauldron;

        // Пруд
        const int pondX = 42, pondY = 28, rx = 5, ry = 3;
        for (int x = pondX - rx; x <= pondX + rx; x++)
        {
            for (int y = pondY - ry; y <= pondY + ry; y++)
            {
                float dx = (x - pondX) / (float)rx;
                float dy = (y - pondY) / (float)ry;
                if (dx * dx + dy * dy <= 1f)
                    _tiles[x, y] = TileType.Water;
            }
        }

        // Отдельные деревья на лугу, но не рядом со стартом
        for (int i = 0; i < 40; i++)
        {
            int x = rng.Next(1, Width - 1);
            int y = rng.Next(8, Height - 1);
            bool nearStart = Math.Abs(x - 30) < 4 && Math.Abs(y - 22) < 4;
            if (_tiles[x, y] == TileType.Grass && !nearStart)
                _tiles[x, y] = TileType.Tree;
        }
    }

    public TileType GetTile(int tx, int ty) => _tiles[tx, ty];

    public bool InBounds(int tx, int ty) => tx >= 0 && ty >= 0 && tx < Width && ty < Height;

    // Какие тайлы сейчас видит камера
    public Rectangle VisibleTiles(Camera camera)
    {
        int startX = Math.Max(0, (int)(camera.Position.X / TileSize));
        int startY = Math.Max(0, (int)(camera.Position.Y / TileSize));
        int endX = Math.Min(Width - 1, (int)((camera.Position.X + Game1.VirtualWidth) / TileSize) + 1);
        int endY = Math.Min(Height - 1, (int)((camera.Position.Y + Game1.VirtualHeight) / TileSize) + 1);
        return new Rectangle(startX, startY, endX - startX + 1, endY - startY + 1);
    }

    // Задевает ли прямоугольник непроходимые тайлы
    public bool BoxCollides(Box b)
    {
        int tx0 = (int)MathF.Floor(b.L / TileSize);
        int tx1 = (int)MathF.Floor((b.R - 0.01f) / TileSize);
        int ty0 = (int)MathF.Floor(b.T / TileSize);
        int ty1 = (int)MathF.Floor((b.B - 0.01f) / TileSize);

        for (int tx = tx0; tx <= tx1; tx++)
            for (int ty = ty0; ty <= ty1; ty++)
                if (IsSolid(tx, ty))
                    return true;

        return false;
    }

    public bool IsSolid(int tx, int ty)
    {
        if (tx < 0 || ty < 0 || tx >= Width || ty >= Height)
            return true; // за краем мира ходить нельзя

        var tile = _tiles[tx, ty];
        return tile == TileType.Tree || tile == TileType.Water || tile == TileType.Cauldron;
    }

    public void Draw(SpriteBatch sb, Texture2D pixel, Camera camera)
    {
        // Рисуем только тайлы, которые видны камере
        var visible = VisibleTiles(camera);
        for (int x = visible.Left; x < visible.Right; x++)
            for (int y = visible.Top; y < visible.Bottom; y++)
                DrawTile(sb, pixel, x, y);
    }

    private void DrawTile(SpriteBatch sb, Texture2D pixel, int x, int y)
    {
        int px = x * TileSize;
        int py = y * TileSize;
        var full = new Rectangle(px, py, TileSize, TileSize);

        switch (_tiles[x, y])
        {
            case TileType.Grass:
                DrawGrass(sb, pixel, x, y, px, py);
                break;

            case TileType.Dirt:
                sb.Draw(pixel, full, new Color(110, 78, 50));
                var furrow = new Color(90, 62, 40);
                sb.Draw(pixel, new Rectangle(px, py + 3, TileSize, 1), furrow);
                sb.Draw(pixel, new Rectangle(px, py + 8, TileSize, 1), furrow);
                sb.Draw(pixel, new Rectangle(px, py + 13, TileSize, 1), furrow);
                break;

            case TileType.Soil:
                sb.Draw(pixel, full, new Color(110, 78, 50));
                var speck = new Color(96, 68, 44);
                sb.Draw(pixel, new Rectangle(px + 3, py + 4, 1, 1), speck);
                sb.Draw(pixel, new Rectangle(px + 11, py + 9, 1, 1), speck);
                sb.Draw(pixel, new Rectangle(px + 7, py + 13, 1, 1), speck);
                break;

            case TileType.Cauldron:
                DrawGrass(sb, pixel, x, y, px, py);
                sb.Draw(pixel, new Rectangle(px + 3, py + 13, 2, 3), new Color(40, 40, 45));    // ножки
                sb.Draw(pixel, new Rectangle(px + 11, py + 13, 2, 3), new Color(40, 40, 45));
                sb.Draw(pixel, new Rectangle(px + 2, py + 6, 12, 8), new Color(50, 50, 58));    // корпус
                sb.Draw(pixel, new Rectangle(px + 1, py + 5, 14, 2), new Color(75, 75, 85));    // край
                sb.Draw(pixel, new Rectangle(px + 3, py + 5, 10, 1), new Color(90, 170, 110));  // варево
                sb.Draw(pixel, new Rectangle(px + 6, py + 3, 1, 1), new Color(150, 220, 160));  // пузырьки
                sb.Draw(pixel, new Rectangle(px + 9, py + 2, 1, 1), new Color(150, 220, 160));
                break;

            case TileType.Water:
                sb.Draw(pixel, full, new Color(52, 96, 140));
                if ((x + y * 3) % 4 == 0)
                    sb.Draw(pixel, new Rectangle(px + 4, py + 6, 5, 1), new Color(90, 140, 180));
                break;

            case TileType.Tree:
                DrawGrass(sb, pixel, x, y, px, py);
                bool deepForest = y < 7; // чем глубже в лес, тем темнее
                var canopy = deepForest ? new Color(24, 40, 30) : new Color(36, 66, 40);
                var light = deepForest ? new Color(34, 54, 40) : new Color(52, 88, 52);
                sb.Draw(pixel, new Rectangle(px + 6, py + 10, 4, 6), new Color(80, 55, 35)); // ствол
                sb.Draw(pixel, new Rectangle(px + 1, py + 1, 14, 11), canopy);               // крона
                sb.Draw(pixel, new Rectangle(px + 3, py + 2, 5, 3), light);                  // блик
                break;
        }
    }

    private static void DrawGrass(SpriteBatch sb, Texture2D pixel, int x, int y, int px, int py)
    {
        var baseColor = (x * 7 + y * 13) % 5 == 0 ? new Color(66, 96, 52) : new Color(74, 105, 58);
        sb.Draw(pixel, new Rectangle(px, py, TileSize, TileSize), baseColor);

        if ((x * 3 + y * 5) % 7 == 0) // травинки
            sb.Draw(pixel, new Rectangle(px + 5, py + 9, 1, 2), new Color(98, 135, 72));
    }
}

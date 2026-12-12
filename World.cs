using System;
using System.Collections.Generic;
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

// Предмет, который рисуется с сортировкой по высоте (деревья, персонажи)
public readonly record struct DrawItem(float SortY, Action<SpriteBatch> Draw);

public class World
{
    public const int TileSize = 16;
    public const int ForestRows = 7; // верхние строки карты — тёмный лес

    public readonly int Width;   // в тайлах
    public readonly int Height;  // в тайлах
    private readonly TileType[,] _tiles;

    // Листы с картинками
    private Texture2D _floor;
    private Texture2D _water;
    private Texture2D _nature;

    // Где на листах лежат нужные картинки (в пикселях)
    private static readonly Rectangle[] GrassVariants =
    {
        new(0, 192, 16, 16),   // чистая трава
        new(16, 192, 16, 16),  // травинки
        new(32, 192, 16, 16),
        new(48, 192, 16, 16),
        new(64, 192, 16, 16),
    };
    private static readonly Rectangle DirtSource = new(320, 160, 16, 16); // земля огорода
    private static readonly Rectangle PathSource = new(16, 16, 16, 16);  // песчаная тропа

    private static readonly Rectangle TreeLime = new(0, 0, 32, 32);
    private static readonly Rectangle TreePine = new(32, 0, 32, 32);
    private static readonly Rectangle TreeDead = new(64, 0, 32, 32);
    private static readonly Rectangle TreeOak = new(96, 0, 32, 32);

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

    public void LoadContent(GraphicsDevice device)
    {
        _floor = Assets.Load(device, "Tilesets/TilesetFloor.png");
        _water = Assets.Load(device, "Tilesets/TilesetWater.png");
        _nature = Assets.Load(device, "Tilesets/TilesetNature.png");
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

        // Пруд: прямоугольник 9x5, углы скруглит сама картинка берега
        const int pondX = 42, pondY = 28;
        for (int x = pondX - 4; x <= pondX + 4; x++)
            for (int y = pondY - 2; y <= pondY + 2; y++)
                _tiles[x, y] = TileType.Water;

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

    // ---------- Отрисовка ----------

    // Земля, вода, тропы. Деревья рисуются отдельно (см. CollectObjects).
    public void DrawGround(SpriteBatch sb, Texture2D pixel, Camera camera)
    {
        var visible = VisibleTiles(camera);
        for (int x = visible.Left; x < visible.Right; x++)
            for (int y = visible.Top; y < visible.Bottom; y++)
                DrawTile(sb, pixel, x, y);
    }

    // Деревья высокие и перекрывают тайлы выше себя, поэтому их надо рисовать
    // вместе с персонажами, отсортировав по высоте.
    public void CollectObjects(Camera camera, List<DrawItem> items)
    {
        var v = VisibleTiles(camera);
        int x0 = Math.Max(0, v.Left - 1);
        int x1 = Math.Min(Width - 1, v.Right);
        int y0 = Math.Max(0, v.Top);
        int y1 = Math.Min(Height - 1, v.Bottom);

        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                if (_tiles[x, y] != TileType.Tree) continue;

                int tx = x, ty = y; // копии для замыкания
                items.Add(new DrawItem((ty + 1) * TileSize, sb => DrawTree(sb, tx, ty)));
            }
        }
    }

    private void DrawTree(SpriteBatch sb, int x, int y)
    {
        int h = Hash(x, y);
        Rectangle source;

        if (y < ForestRows)
            source = h % 10 < 7 ? TreeDead : TreePine;            // в лесу чаще голые деревья
        else if (x == 0 || x == Width - 1 || y == Height - 1)
            source = TreePine;                                    // по краю карты — ели
        else
            source = (h % 3) switch { 0 => TreeLime, 1 => TreePine, _ => TreeOak };

        // Спрайт 32x32: ствол стоит на нижней клетке, крона уходит вверх
        var position = new Vector2(x * TileSize - 8, y * TileSize + TileSize - 32);
        sb.Draw(_nature, position, source, ForestTint(y));
    }

    private void DrawTile(SpriteBatch sb, Texture2D pixel, int x, int y)
    {
        var pos = new Vector2(x * TileSize, y * TileSize);
        var tint = ForestTint(y);

        switch (_tiles[x, y])
        {
            case TileType.Dirt:
                sb.Draw(_floor, pos, PathSource, tint);
                break;

            case TileType.Soil:
                sb.Draw(_floor, pos, DirtSource, tint);
                break;

            case TileType.Water:
                DrawWater(sb, x, y, pos);
                break;

            case TileType.Cauldron:
                DrawGrass(sb, x, y, pos, tint);
                DrawCauldron(sb, pixel, (int)pos.X, (int)pos.Y);
                break;

            default: // трава (и земля под деревьями)
                DrawGrass(sb, x, y, pos, tint);
                break;
        }
    }

    private void DrawGrass(SpriteBatch sb, int x, int y, Vector2 pos, Color tint)
    {
        int h = Hash(x, y);
        var source = h % 10 < 6 ? GrassVariants[0] : GrassVariants[1 + (h / 10) % 4];
        sb.Draw(_floor, pos, source, tint);
    }

    // Пруд: 3x3 заготовка с берегом, выбираем клетку по соседям
    private void DrawWater(SpriteBatch sb, int x, int y, Vector2 pos)
    {
        bool up = !IsWater(x, y - 1);
        bool down = !IsWater(x, y + 1);
        bool left = !IsWater(x - 1, y);
        bool right = !IsWater(x + 1, y);

        int col = left ? 0 : right ? 2 : 1;
        int row = up ? 0 : down ? 2 : 1;

        sb.Draw(_water, pos, new Rectangle(col * 16, 96 + row * 16, 16, 16), Color.White);
    }

    private bool IsWater(int x, int y) => InBounds(x, y) && _tiles[x, y] == TileType.Water;

    // Пока котёл нарисован кодом
    private static void DrawCauldron(SpriteBatch sb, Texture2D pixel, int px, int py)
    {
        sb.Draw(pixel, new Rectangle(px + 3, py + 13, 2, 3), new Color(40, 40, 45));    // ножки
        sb.Draw(pixel, new Rectangle(px + 11, py + 13, 2, 3), new Color(40, 40, 45));
        sb.Draw(pixel, new Rectangle(px + 2, py + 6, 12, 8), new Color(50, 50, 58));    // корпус
        sb.Draw(pixel, new Rectangle(px + 1, py + 5, 14, 2), new Color(75, 75, 85));    // край
        sb.Draw(pixel, new Rectangle(px + 3, py + 5, 10, 1), new Color(90, 170, 110));  // варево
        sb.Draw(pixel, new Rectangle(px + 6, py + 3, 1, 1), new Color(150, 220, 160));  // пузырьки
        sb.Draw(pixel, new Rectangle(px + 9, py + 2, 1, 1), new Color(150, 220, 160));
    }

    // Чем глубже в лес (меньше y), тем темнее и синее
    private static Color ForestTint(int y)
    {
        if (y >= ForestRows) return Color.White;
        float t = y / (float)ForestRows; // 0 — самый тёмный край
        return Color.Lerp(new Color(70, 80, 110), Color.White, t);
    }

    // Простое «случайное» число из координат, чтобы вид тайла не менялся от кадра к кадру
    private static int Hash(int x, int y)
    {
        unchecked
        {
            return (int)(((uint)x * 73856093u) ^ ((uint)y * 19349663u)) & 0x7fffffff;
        }
    }
}

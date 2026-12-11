using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

public enum Tool
{
    Hoe,         // мотыга
    Seeds,       // семена
    WateringCan  // лейка
}

public class Crop
{
    public const int MaxStage = 3; // 0 семя, 1 росток, 2 куст, 3 созрело
    public int Stage;
    public bool IsMature => Stage >= MaxStage;
}

public class SoilTile
{
    public bool Tilled;
    public bool Watered;
    public Crop Crop;
}

public class Farm
{
    private readonly World _world;
    private readonly SoilTile[,] _soil; // null там, где не огород

    public int Day { get; private set; } = 1;
    public int HerbsHarvested { get; private set; }

    public Farm(World world)
    {
        _world = world;
        _soil = new SoilTile[world.Width, world.Height];

        for (int x = 0; x < world.Width; x++)
            for (int y = 0; y < world.Height; y++)
                if (world.GetTile(x, y) == TileType.Soil)
                    _soil[x, y] = new SoilTile();
    }

    // Возвращает true, если действие что-то сделало
    public bool UseTool(Tool tool, Point tile)
    {
        if (!_world.InBounds(tile.X, tile.Y)) return false;

        var soil = _soil[tile.X, tile.Y];
        if (soil == null) return false;

        // Созревшее растение собираем любым инструментом
        if (soil.Crop is { IsMature: true })
        {
            soil.Crop = null;
            HerbsHarvested++;
            return true;
        }

        switch (tool)
        {
            case Tool.Hoe:
                if (!soil.Tilled) { soil.Tilled = true; return true; }
                break;

            case Tool.Seeds:
                if (soil.Tilled && soil.Crop == null) { soil.Crop = new Crop(); return true; }
                break;

            case Tool.WateringCan:
                if (soil.Tilled && !soil.Watered) { soil.Watered = true; return true; }
                break;
        }

        return false;
    }

    // Сон: политые растения подрастают, полив высыхает
    public void NextDay()
    {
        Day++;

        foreach (var soil in _soil)
        {
            if (soil == null) continue;

            if (soil.Crop != null && soil.Watered && !soil.Crop.IsMature)
                soil.Crop.Stage++;

            soil.Watered = false;
        }
    }

    public void Draw(SpriteBatch sb, Texture2D pixel, Camera camera)
    {
        var visible = _world.VisibleTiles(camera);

        for (int x = visible.Left; x < visible.Right; x++)
        {
            for (int y = visible.Top; y < visible.Bottom; y++)
            {
                var soil = _soil[x, y];
                if (soil == null || !soil.Tilled) continue;

                int px = x * World.TileSize;
                int py = y * World.TileSize;

                // Вскопанная земля: мокрая темнее
                var ground = soil.Watered ? new Color(62, 42, 28) : new Color(88, 58, 36);
                var furrow = soil.Watered ? new Color(48, 32, 22) : new Color(70, 46, 28);
                sb.Draw(pixel, new Rectangle(px, py, World.TileSize, World.TileSize), ground);
                sb.Draw(pixel, new Rectangle(px + 1, py + 4, 14, 1), furrow);
                sb.Draw(pixel, new Rectangle(px + 1, py + 11, 14, 1), furrow);

                if (soil.Crop != null)
                    DrawCrop(sb, pixel, soil.Crop, px, py);
            }
        }
    }

    private static void DrawCrop(SpriteBatch sb, Texture2D pixel, Crop crop, int px, int py)
    {
        var stem = new Color(90, 160, 70);
        var leaf = new Color(70, 140, 60);

        switch (crop.Stage)
        {
            case 0: // семена
                var seed = new Color(200, 170, 110);
                sb.Draw(pixel, new Rectangle(px + 6, py + 8, 1, 1), seed);
                sb.Draw(pixel, new Rectangle(px + 9, py + 9, 1, 1), seed);
                break;

            case 1: // росток
                sb.Draw(pixel, new Rectangle(px + 7, py + 8, 1, 3), stem);
                sb.Draw(pixel, new Rectangle(px + 5, py + 8, 2, 1), leaf);
                sb.Draw(pixel, new Rectangle(px + 8, py + 7, 2, 1), leaf);
                break;

            case 2: // кустик
                sb.Draw(pixel, new Rectangle(px + 7, py + 5, 1, 7), stem);
                sb.Draw(pixel, new Rectangle(px + 4, py + 7, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 8, py + 5, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 5, py + 10, 2, 1), leaf);
                break;

            default: // созревшая трава с цветками — можно собирать
                sb.Draw(pixel, new Rectangle(px + 7, py + 4, 1, 8), stem);
                sb.Draw(pixel, new Rectangle(px + 4, py + 7, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 8, py + 6, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 4, py + 10, 3, 1), leaf);
                sb.Draw(pixel, new Rectangle(px + 6, py + 1, 3, 3), new Color(150, 100, 190));
                sb.Draw(pixel, new Rectangle(px + 7, py + 1, 1, 1), new Color(200, 160, 230));
                break;
        }
    }
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

public class Crop
{
    public ItemData Seed;   // из каких семян растёт (там же — какая трава и сколько дней)
    public int DaysGrown;   // сколько политых дней уже прошло

    public bool IsMature => DaysGrown >= Seed.GrowthDays;

    // Стадия для отрисовки: 0 семя, 1 росток, 2 куст, 3 созрело
    public int Stage => IsMature ? 3 : Math.Min(2, DaysGrown * 3 / Seed.GrowthDays);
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
    private readonly Random _rng = new();

    public int Day { get; private set; } = 1;

    public Farm(World world)
    {
        _world = world;
        _soil = new SoilTile[world.Width, world.Height];

        for (int x = 0; x < world.Width; x++)
            for (int y = 0; y < world.Height; y++)
                if (world.GetTile(x, y) == TileType.Soil)
                    _soil[x, y] = new SoilTile();
    }

    // Действие с клеткой предметом из выбранного слота.
    // Возвращает сообщение для игрока или null.
    public string Interact(Point tile, Inventory inventory, int slotIndex)
    {
        if (!_world.InBounds(tile.X, tile.Y)) return null;

        var soil = _soil[tile.X, tile.Y];
        if (soil == null) return null;

        // Созревшее растение собирается в любом случае
        if (soil.Crop is { IsMature: true })
        {
            var herb = soil.Crop.Seed.Herb;
            if (!inventory.HasRoomFor(herb))
                return "Инвентарь полон";

            inventory.Add(herb);
            bool gotSeed = _rng.NextDouble() < 0.5 && inventory.Add(soil.Crop.Seed);
            soil.Crop = null;

            return gotSeed ? $"+1 {herb.Name}, +1 семя" : $"+1 {herb.Name}";
        }

        var stack = inventory.Slots[slotIndex];
        if (stack == null) return null;
        var item = stack.Item;

        switch (item.Kind)
        {
            case ItemKind.Tool when item.Tool == ToolType.Hoe:
                soil.Tilled = true;
                return null;

            case ItemKind.Tool when item.Tool == ToolType.WateringCan:
                if (!soil.Tilled) return "Сначала вскопай землю";
                soil.Watered = true;
                return null;

            case ItemKind.Seed:
                if (!soil.Tilled) return "Сначала вскопай землю";
                if (soil.Crop != null) return null;
                soil.Crop = new Crop { Seed = item };
                inventory.RemoveOne(slotIndex);
                return null;
        }

        return null;
    }

    // Сон: политые растения растут, полив высыхает
    public void NextDay()
    {
        Day++;

        foreach (var soil in _soil)
        {
            if (soil == null) continue;

            if (soil.Crop != null && soil.Watered && !soil.Crop.IsMature)
                soil.Crop.DaysGrown++;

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
        var herb = crop.Seed.Herb;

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

            default: // созрело: цветок в цветах конкретной травы
                sb.Draw(pixel, new Rectangle(px + 7, py + 4, 1, 8), stem);
                sb.Draw(pixel, new Rectangle(px + 4, py + 7, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 8, py + 6, 3, 2), leaf);
                sb.Draw(pixel, new Rectangle(px + 4, py + 10, 3, 1), leaf);
                sb.Draw(pixel, new Rectangle(px + 5, py + 1, 5, 4), herb.Color);
                sb.Draw(pixel, new Rectangle(px + 7, py + 2, 1, 2), herb.Accent);
                break;
        }
    }
}

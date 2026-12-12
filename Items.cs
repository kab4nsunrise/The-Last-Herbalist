using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TheLastHerbalist;

public enum ItemKind { Tool, Seed, Herb, Potion }
public enum ToolType { None, Hoe, WateringCan }

// Описание предмета: что это, как называется, как выглядит
public class ItemData
{
    public string Id;         // постоянное имя для сохранений
    public string Name;
    public ItemKind Kind;
    public ToolType Tool;
    public ItemData Herb;     // для семян: какая трава из них вырастет
    public int GrowthDays;    // для семян: сколько политых дней нужно расти
    public Color Color;       // основной цвет (цветок/листья)
    public Color Accent;      // второй цвет (серединка цветка)

    public bool Stackable => Kind != ItemKind.Tool;
}

// Все предметы игры в одном месте
public static class Items
{
    public static readonly ItemData Hoe = new() { Id = "hoe", Name = "Мотыга", Kind = ItemKind.Tool, Tool = ToolType.Hoe };
    public static readonly ItemData WateringCan = new() { Id = "watering_can", Name = "Лейка", Kind = ItemKind.Tool, Tool = ToolType.WateringCan };

    // Травы
    public static readonly ItemData Chamomile = new()
    {
        Id = "chamomile", Name = "Ромашка", Kind = ItemKind.Herb,
        Color = new Color(240, 240, 230), Accent = new Color(230, 200, 60)
    };
    public static readonly ItemData Mint = new()
    {
        Id = "mint", Name = "Мята", Kind = ItemKind.Herb,
        Color = new Color(110, 200, 130), Accent = new Color(170, 230, 180)
    };
    public static readonly ItemData Wormwood = new()
    {
        Id = "wormwood", Name = "Полынь", Kind = ItemKind.Herb,
        Color = new Color(170, 180, 165), Accent = new Color(205, 210, 190)
    };

    // Семена
    public static readonly ItemData ChamomileSeeds = new()
    {
        Id = "chamomile_seeds", Name = "Семена ромашки", Kind = ItemKind.Seed, Herb = Chamomile, GrowthDays = 3,
        Color = Chamomile.Color, Accent = Chamomile.Accent
    };
    public static readonly ItemData MintSeeds = new()
    {
        Id = "mint_seeds", Name = "Семена мяты", Kind = ItemKind.Seed, Herb = Mint, GrowthDays = 2,
        Color = Mint.Color, Accent = Mint.Accent
    };
    public static readonly ItemData WormwoodSeeds = new()
    {
        Id = "wormwood_seeds", Name = "Семена полыни", Kind = ItemKind.Seed, Herb = Wormwood, GrowthDays = 5,
        Color = Wormwood.Color, Accent = Wormwood.Accent
    };

    // Зелья
    public static readonly ItemData SleepTea = new()
    {
        Id = "sleep_tea", Name = "Отвар от бессонницы", Kind = ItemKind.Potion,
        Color = new Color(235, 210, 120), Accent = new Color(255, 240, 180)
    };
    public static readonly ItemData ColdTincture = new()
    {
        Id = "cold_tincture", Name = "Настой от простуды", Kind = ItemKind.Potion,
        Color = new Color(90, 190, 150), Accent = new Color(160, 230, 200)
    };
    public static readonly ItemData FeverTincture = new()
    {
        Id = "fever_tincture", Name = "Горькая настойка от лихорадки", Kind = ItemKind.Potion,
        Color = new Color(120, 90, 160), Accent = new Color(180, 150, 210)
    };

    // Поиск предмета по идентификатору (нужен при загрузке сохранения).
    // Объявлен последним, чтобы все предметы выше уже были созданы.
    private static readonly Dictionary<string, ItemData> ById = new()
    {
        [Hoe.Id] = Hoe,
        [WateringCan.Id] = WateringCan,
        [Chamomile.Id] = Chamomile,
        [Mint.Id] = Mint,
        [Wormwood.Id] = Wormwood,
        [ChamomileSeeds.Id] = ChamomileSeeds,
        [MintSeeds.Id] = MintSeeds,
        [WormwoodSeeds.Id] = WormwoodSeeds,
        [SleepTea.Id] = SleepTea,
        [ColdTincture.Id] = ColdTincture,
        [FeverTincture.Id] = FeverTincture,
    };

    public static ItemData Find(string id) =>
        id != null && ById.TryGetValue(id, out var item) ? item : null;
}

public class ItemStack
{
    public ItemData Item;
    public int Count;

    public ItemStack(ItemData item, int count)
    {
        Item = item;
        Count = count;
    }
}

public class Inventory
{
    public const int Size = 9;
    public readonly ItemStack[] Slots = new ItemStack[Size];

    public int Coins;

    // Добавить предмет: сначала в существующую стопку, иначе в пустой слот
    public bool Add(ItemData item, int count = 1)
    {
        if (item.Stackable)
        {
            foreach (var stack in Slots)
            {
                if (stack != null && stack.Item == item)
                {
                    stack.Count += count;
                    return true;
                }
            }
        }

        for (int i = 0; i < Size; i++)
        {
            if (Slots[i] == null)
            {
                Slots[i] = new ItemStack(item, count);
                return true;
            }
        }

        return false; // инвентарь полон
    }

    public bool HasRoomFor(ItemData item)
    {
        if (item.Stackable && Array.Exists(Slots, s => s != null && s.Item == item))
            return true;
        return Array.Exists(Slots, s => s == null);
    }

    public int Count(ItemData item)
    {
        int total = 0;
        foreach (var stack in Slots)
            if (stack != null && stack.Item == item)
                total += stack.Count;
        return total;
    }

    // Забрать нужное количество предмета из любых слотов
    public void Remove(ItemData item, int count)
    {
        for (int i = 0; i < Size && count > 0; i++)
        {
            var stack = Slots[i];
            if (stack == null || stack.Item != item) continue;

            int take = Math.Min(count, stack.Count);
            stack.Count -= take;
            count -= take;
            if (stack.Count <= 0) Slots[i] = null;
        }
    }

    public void RemoveOne(int index)
    {
        var stack = Slots[index];
        if (stack == null) return;

        stack.Count--;
        if (stack.Count <= 0)
            Slots[index] = null;
    }
}

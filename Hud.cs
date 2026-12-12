using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

public static class Hud
{
    public const int SlotSize = 18;
    public const int SlotGap = 2;

    private static readonly Color TextColor = new(240, 230, 200);

    private static int HotbarWidth => Inventory.Size * SlotSize + (Inventory.Size - 1) * SlotGap;
    private static int HotbarX => (Game1.VirtualWidth - HotbarWidth) / 2;
    private static int HotbarY => Game1.VirtualHeight - SlotSize - 4;
    private static int SlotX(int i) => HotbarX + i * (SlotSize + SlotGap);

    // Пиксельный слой интерфейса (рисуется в 320x180)
    public static void DrawPixels(SpriteBatch sb, Texture2D pixel, Inventory inventory, int selected)
    {
        // Значок монеты справа сверху
        int cx = Game1.VirtualWidth - 10;
        sb.Draw(pixel, new Rectangle(cx + 1, 4, 4, 6), new Color(230, 190, 60));
        sb.Draw(pixel, new Rectangle(cx, 5, 6, 4), new Color(230, 190, 60));
        sb.Draw(pixel, new Rectangle(cx + 2, 6, 2, 2), new Color(250, 225, 120));

        for (int i = 0; i < Inventory.Size; i++)
        {
            int x = SlotX(i);
            int y = HotbarY;
            var rect = new Rectangle(x, y, SlotSize, SlotSize);

            sb.Draw(pixel, rect, new Color(30, 24, 20, 220));
            DrawBorder(sb, pixel, rect, i == selected ? new Color(240, 210, 120) : new Color(90, 75, 60));

            var stack = inventory.Slots[i];
            if (stack != null)
                DrawItemIcon(sb, pixel, stack.Item, x + 1, y + 1);
        }
    }

    // Текстовый слой (рисуется поверх, в разрешении экрана)
    public static void DrawText(SpriteBatch sb, UiText text, Farm farm, Inventory inventory,
                                int selected, string message, float messageAlpha, string hint)
    {
        text.Draw(sb, $"День {farm.Day}", new Vector2(4, 2), TextColor);

        text.Draw(sb, "J — журнал   F5 — сохранить", new Vector2(4, 12), new Color(170, 160, 140), 6);

        string coins = inventory.Coins.ToString();
        var coinSize = text.Measure(coins);
        text.Draw(sb, coins, new Vector2(Game1.VirtualWidth - 14 - coinSize.X, 2), TextColor);

        // Количество предметов в углу слота
        for (int i = 0; i < Inventory.Size; i++)
        {
            var stack = inventory.Slots[i];
            if (stack == null || !stack.Item.Stackable) continue;

            string count = stack.Count.ToString();
            var size = text.Measure(count, 6);
            text.Draw(sb, count,
                new Vector2(SlotX(i) + SlotSize - 2 - size.X, HotbarY + SlotSize - 1 - size.Y),
                Color.White, 6);
        }

        // Название выбранного предмета над панелью
        var selectedStack = inventory.Slots[selected];
        if (selectedStack != null)
            text.DrawCentered(sb, selectedStack.Item.Name, HotbarY - 11, TextColor);

        // Всплывающее сообщение, а если его нет — подсказка
        if (message != null && messageAlpha > 0f)
            text.DrawCentered(sb, message, HotbarY - 22, new Color(255, 220, 140) * messageAlpha);
        else if (hint != null)
            text.DrawCentered(sb, hint, HotbarY - 22, new Color(200, 200, 200), 6);
    }

    public static void DrawBorder(SpriteBatch sb, Texture2D pixel, Rectangle r, Color color)
    {
        sb.Draw(pixel, new Rectangle(r.X, r.Y, r.Width, 1), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Y, 1, r.Height), color);
        sb.Draw(pixel, new Rectangle(r.Right - 1, r.Y, 1, r.Height), color);
    }

    private static void DrawItemIcon(SpriteBatch sb, Texture2D pixel, ItemData item, int x, int y)
    {
        switch (item.Kind)
        {
            case ItemKind.Tool when item.Tool == ToolType.Hoe:
                for (int i = 0; i < 9; i++)
                    sb.Draw(pixel, new Rectangle(x + 3 + i, y + 13 - i, 1, 1), new Color(140, 100, 60));
                sb.Draw(pixel, new Rectangle(x + 10, y + 3, 4, 2), new Color(170, 170, 180));
                sb.Draw(pixel, new Rectangle(x + 12, y + 5, 2, 2), new Color(170, 170, 180));
                break;

            case ItemKind.Tool when item.Tool == ToolType.WateringCan:
                var can = new Color(80, 130, 190);
                var canDark = new Color(60, 100, 150);
                sb.Draw(pixel, new Rectangle(x + 3, y + 7, 8, 6), can);
                sb.Draw(pixel, new Rectangle(x + 5, y + 4, 4, 1), canDark);
                sb.Draw(pixel, new Rectangle(x + 4, y + 5, 1, 2), canDark);
                sb.Draw(pixel, new Rectangle(x + 9, y + 5, 1, 2), canDark);
                sb.Draw(pixel, new Rectangle(x + 11, y + 8, 2, 1), can);
                sb.Draw(pixel, new Rectangle(x + 13, y + 6, 1, 2), can);
                break;

            case ItemKind.Seed:
                // мешочек, перевязанный ниткой, с меткой цвета травы
                sb.Draw(pixel, new Rectangle(x + 4, y + 6, 8, 8), new Color(190, 160, 110));
                sb.Draw(pixel, new Rectangle(x + 6, y + 4, 4, 2), new Color(150, 120, 80));
                sb.Draw(pixel, new Rectangle(x + 6, y + 8, 4, 4), item.Color);
                sb.Draw(pixel, new Rectangle(x + 7, y + 9, 2, 2), item.Accent);
                break;

            case ItemKind.Potion:
                var glass = new Color(180, 200, 210);
                sb.Draw(pixel, new Rectangle(x + 6, y + 1, 4, 1), new Color(140, 100, 60)); // пробка
                sb.Draw(pixel, new Rectangle(x + 6, y + 2, 4, 3), glass);                   // горлышко
                sb.Draw(pixel, new Rectangle(x + 4, y + 5, 8, 9), glass);                   // колба
                sb.Draw(pixel, new Rectangle(x + 5, y + 8, 6, 5), item.Color);              // зелье
                sb.Draw(pixel, new Rectangle(x + 6, y + 8, 2, 1), item.Accent);
                sb.Draw(pixel, new Rectangle(x + 5, y + 6, 1, 2), Color.White);             // блик
                break;

            case ItemKind.Herb:
                // веточка с цветком
                sb.Draw(pixel, new Rectangle(x + 7, y + 6, 1, 8), new Color(90, 160, 70));
                sb.Draw(pixel, new Rectangle(x + 4, y + 9, 3, 2), new Color(70, 140, 60));
                sb.Draw(pixel, new Rectangle(x + 8, y + 8, 3, 2), new Color(70, 140, 60));
                sb.Draw(pixel, new Rectangle(x + 5, y + 2, 5, 4), item.Color);
                sb.Draw(pixel, new Rectangle(x + 7, y + 3, 1, 2), item.Accent);
                break;
        }
    }
}

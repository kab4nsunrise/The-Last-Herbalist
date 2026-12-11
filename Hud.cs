using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Крошечный пиксельный шрифт 3x5, чтобы не возиться пока с загрузкой шрифтов
public static class PixelFont
{
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['0'] = new[] { "111", "101", "101", "101", "111" },
        ['1'] = new[] { "010", "110", "010", "010", "111" },
        ['2'] = new[] { "111", "001", "111", "100", "111" },
        ['3'] = new[] { "111", "001", "111", "001", "111" },
        ['4'] = new[] { "101", "101", "111", "001", "001" },
        ['5'] = new[] { "111", "100", "111", "001", "111" },
        ['6'] = new[] { "111", "100", "111", "101", "111" },
        ['7'] = new[] { "111", "001", "001", "001", "001" },
        ['8'] = new[] { "111", "101", "111", "101", "111" },
        ['9'] = new[] { "111", "101", "111", "001", "111" },
        ['D'] = new[] { "110", "101", "101", "101", "110" },
        ['A'] = new[] { "010", "101", "111", "101", "101" },
        ['Y'] = new[] { "101", "101", "010", "010", "010" },
    };

    public static int Measure(string text) => text.Length * 4 - 1;

    public static void Draw(SpriteBatch sb, Texture2D pixel, string text, int x, int y, Color color)
    {
        int cx = x;
        foreach (char ch in text.ToUpperInvariant())
        {
            if (Glyphs.TryGetValue(ch, out var rows))
            {
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < rows[r].Length; c++)
                        if (rows[r][c] == '1')
                            sb.Draw(pixel, new Rectangle(cx + c, y + r, 1, 1), color);
            }
            cx += 4;
        }
    }

    // Текст с тенью, чтобы читался на любом фоне
    public static void DrawShadowed(SpriteBatch sb, Texture2D pixel, string text, int x, int y, Color color)
    {
        Draw(sb, pixel, text, x + 1, y + 1, new Color(0, 0, 0, 150));
        Draw(sb, pixel, text, x, y, color);
    }
}

public static class Hud
{
    private const int SlotSize = 18;
    private const int SlotGap = 2;
    private static readonly Color TextColor = new(240, 230, 200);

    public static void Draw(SpriteBatch sb, Texture2D pixel, Farm farm, Tool selected)
    {
        // День — слева сверху
        PixelFont.DrawShadowed(sb, pixel, $"DAY {farm.Day}", 4, 4, TextColor);

        // Собранные травы — справа сверху
        string herbs = farm.HerbsHarvested.ToString();
        int textX = Game1.VirtualWidth - 4 - PixelFont.Measure(herbs);
        PixelFont.DrawShadowed(sb, pixel, herbs, textX, 4, TextColor);
        sb.Draw(pixel, new Rectangle(textX - 5, 6, 1, 4), new Color(90, 160, 70));
        sb.Draw(pixel, new Rectangle(textX - 6, 3, 3, 3), new Color(150, 100, 190));

        // Панель инструментов — снизу по центру
        var tools = new[] { Tool.Hoe, Tool.Seeds, Tool.WateringCan };
        int total = tools.Length * SlotSize + (tools.Length - 1) * SlotGap;
        int startX = (Game1.VirtualWidth - total) / 2;
        int y = Game1.VirtualHeight - SlotSize - 4;

        for (int i = 0; i < tools.Length; i++)
        {
            int x = startX + i * (SlotSize + SlotGap);
            bool isSelected = tools[i] == selected;

            sb.Draw(pixel, new Rectangle(x, y, SlotSize, SlotSize), new Color(30, 24, 20, 220));
            DrawBorder(sb, pixel, new Rectangle(x, y, SlotSize, SlotSize),
                isSelected ? new Color(240, 210, 120) : new Color(90, 75, 60));

            DrawToolIcon(sb, pixel, tools[i], x + 1, y + 1);
            PixelFont.Draw(sb, pixel, (i + 1).ToString(), x + 2, y + 2, new Color(160, 150, 130));
        }
    }

    public static void DrawBorder(SpriteBatch sb, Texture2D pixel, Rectangle r, Color color)
    {
        sb.Draw(pixel, new Rectangle(r.X, r.Y, r.Width, 1), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Y, 1, r.Height), color);
        sb.Draw(pixel, new Rectangle(r.Right - 1, r.Y, 1, r.Height), color);
    }

    private static void DrawToolIcon(SpriteBatch sb, Texture2D pixel, Tool tool, int x, int y)
    {
        switch (tool)
        {
            case Tool.Hoe:
                for (int i = 0; i < 9; i++) // черенок по диагонали
                    sb.Draw(pixel, new Rectangle(x + 3 + i, y + 13 - i, 1, 1), new Color(140, 100, 60));
                sb.Draw(pixel, new Rectangle(x + 10, y + 3, 4, 2), new Color(170, 170, 180)); // лезвие
                sb.Draw(pixel, new Rectangle(x + 12, y + 5, 2, 2), new Color(170, 170, 180));
                break;

            case Tool.Seeds:
                sb.Draw(pixel, new Rectangle(x + 4, y + 6, 8, 8), new Color(190, 160, 110)); // мешочек
                sb.Draw(pixel, new Rectangle(x + 6, y + 4, 4, 2), new Color(150, 120, 80));
                var seed = new Color(90, 60, 30);
                sb.Draw(pixel, new Rectangle(x + 6, y + 9, 1, 1), seed);
                sb.Draw(pixel, new Rectangle(x + 9, y + 10, 1, 1), seed);
                sb.Draw(pixel, new Rectangle(x + 7, y + 12, 1, 1), seed);
                break;

            case Tool.WateringCan:
                sb.Draw(pixel, new Rectangle(x + 3, y + 7, 8, 6), new Color(80, 130, 190));  // корпус
                sb.Draw(pixel, new Rectangle(x + 5, y + 4, 4, 1), new Color(60, 100, 150));  // ручка
                sb.Draw(pixel, new Rectangle(x + 4, y + 5, 1, 2), new Color(60, 100, 150));
                sb.Draw(pixel, new Rectangle(x + 9, y + 5, 1, 2), new Color(60, 100, 150));
                sb.Draw(pixel, new Rectangle(x + 11, y + 8, 2, 1), new Color(80, 130, 190)); // носик
                sb.Draw(pixel, new Rectangle(x + 13, y + 6, 1, 2), new Color(80, 130, 190));
                break;
        }
    }
}

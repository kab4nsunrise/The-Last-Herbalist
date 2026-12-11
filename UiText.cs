using System;
using System.IO;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Рисует текст шрифтом .ttf поверх игры, в разрешении экрана.
// Координаты принимает в «пикселях игры» (320x180) и сам пересчитывает в экранные,
// поэтому текст остаётся чётким при любом масштабе.
public class UiText
{
    private readonly FontSystem _fontSystem = new();

    public int Scale = 1;     // во сколько раз игра растянута на экран
    public Point Offset;      // отступ картинки игры от края окна

    public UiText(string fontPath)
    {
        _fontSystem.AddFont(File.ReadAllBytes(fontPath));
    }

    private SpriteFontBase Font(float size) => _fontSystem.GetFont((int)(size * Scale));

    // Размер текста в пикселях игры
    public Vector2 Measure(string text, float size = 8f) => Font(size).MeasureString(text) / Scale;

    public void Draw(SpriteBatch sb, string text, Vector2 pos, Color color, float size = 8f)
    {
        var font = Font(size);
        var screen = new Vector2(
            Offset.X + MathF.Round(pos.X) * Scale,
            Offset.Y + MathF.Round(pos.Y) * Scale);

        var shadow = Color.Black * (color.A / 255f * 0.6f);
        sb.DrawString(font, text, screen + new Vector2(Scale, Scale), shadow);
        sb.DrawString(font, text, screen, color);
    }

    public void DrawCentered(SpriteBatch sb, string text, float y, Color color, float size = 8f)
    {
        var s = Measure(text, size);
        Draw(sb, text, new Vector2((Game1.VirtualWidth - s.X) / 2f, y), color, size);
    }
}

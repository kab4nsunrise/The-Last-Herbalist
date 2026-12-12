using System;
using System.IO;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Загрузка картинок из папки Assets (без контент-пайплайна MonoGame)
public static class Assets
{
    public static Texture2D Load(GraphicsDevice device, string relativePath)
    {
        // Сначала ищем рядом с exe, а если нет — в папке проекта
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", relativePath);
        if (!File.Exists(path))
            path = Path.Combine("Assets", relativePath);

        if (!File.Exists(path))
            throw new FileNotFoundException($"Не найдена картинка: Assets/{relativePath}");

        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(device, stream);
    }
}

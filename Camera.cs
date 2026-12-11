using System;
using Microsoft.Xna.Framework;

namespace TheLastHerbalist;

public class Camera
{
    // Левый верхний угол того, что видит камера, в координатах мира
    public Vector2 Position;

    // Чем больше, тем быстрее камера догоняет персонажа
    public float Smoothness = 10f;

    // Мгновенно поставить камеру на цель (при старте)
    public void Snap(Vector2 target, World world)
    {
        Position = ClampToWorld(target - HalfScreen, world);
    }

    // Плавно следовать за целью
    public void Follow(Vector2 target, World world, float dt)
    {
        var desired = ClampToWorld(target - HalfScreen, world);
        float t = 1f - MathF.Exp(-Smoothness * dt); // плавность, не зависящая от FPS
        Position = Vector2.Lerp(Position, desired, t);
    }

    // Матрица сдвига для SpriteBatch. Округляем до целых пикселей,
    // чтобы пиксель-арт не дрожал.
    public Matrix Transform =>
        Matrix.CreateTranslation(-MathF.Round(Position.X), -MathF.Round(Position.Y), 0f);

    private static Vector2 HalfScreen => new(Game1.VirtualWidth / 2f, Game1.VirtualHeight / 2f);

    private static Vector2 ClampToWorld(Vector2 p, World world)
    {
        return new Vector2(
            MathHelper.Clamp(p.X, 0, world.PixelWidth - Game1.VirtualWidth),
            MathHelper.Clamp(p.Y, 0, world.PixelHeight - Game1.VirtualHeight));
    }
}

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TheLastHerbalist;

public enum Facing { Up, Down, Left, Right }

public class Player
{
    public Vector2 Position;
    public float Speed = 60f; // пикселей в секунду
    public CharacterSprite Sprite; // если не задан, рисуем цветной прямоугольник

    public const int Width = 10;
    public const int Height = 14;

    public Vector2 Center => Position + new Vector2(Width / 2f, Height / 2f);

    // Хитбокс — только ноги (нижние 5 пикселей), как в Stardew:
    // голова может заходить «за» дерево, а ноги — нет
    public Box FeetBox => new(Position.X + 1, Position.Y + Height - 5, Position.X + Width - 1, Position.Y + Height);

    // Куда смотрит персонаж
    public Facing Facing { get; private set; } = Facing.Down;

    // Клетка перед персонажем — с ней он взаимодействует
    public Point TargetTile
    {
        get
        {
            float feetX = Position.X + Width / 2f;
            float feetY = Position.Y + Height - 3;
            int tx = (int)MathF.Floor(feetX / World.TileSize);
            int ty = (int)MathF.Floor(feetY / World.TileSize);

            return Facing switch
            {
                Facing.Up => new Point(tx, ty - 1),
                Facing.Down => new Point(tx, ty + 1),
                Facing.Left => new Point(tx - 1, ty),
                _ => new Point(tx + 1, ty),
            };
        }
    }

    public Player(Vector2 startPosition)
    {
        Position = startPosition;
    }

    public void Update(GameTime gameTime, KeyboardState keyboard, World world, IReadOnlyList<Npc> npcs)
    {
        var direction = Vector2.Zero;

        // WASD + стрелки
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up))    direction.Y -= 1;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down))  direction.Y += 1;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left))  direction.X -= 1;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) direction.X += 1;

        // Запоминаем направление взгляда
        if (direction.Y < 0) Facing = Facing.Up;
        else if (direction.Y > 0) Facing = Facing.Down;
        else if (direction.X < 0) Facing = Facing.Left;
        else if (direction.X > 0) Facing = Facing.Right;

        bool moving = direction != Vector2.Zero;
        if (moving)
            direction.Normalize();

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Vector2 move = direction * Speed * dt;

        // Двигаемся по осям отдельно: так можно скользить вдоль стены,
        // а не застревать, если упёрся по диагонали
        Position.X += move.X;
        if (CollidesWith(world, npcs)) Position.X -= move.X;

        Position.Y += move.Y;
        if (CollidesWith(world, npcs)) Position.Y -= move.Y;

        Sprite?.Update(dt, moving);
    }

    private bool CollidesWith(World world, IReadOnlyList<Npc> npcs)
    {
        var feet = FeetBox;

        if (world.BoxCollides(feet))
            return true;

        foreach (var npc in npcs)
            if (feet.Overlaps(npc.FeetBox))
                return true;

        return false;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        if (Sprite != null)
        {
            Sprite.Draw(spriteBatch, Position, Facing);
            return;
        }

        int x = (int)MathF.Round(Position.X);
        int y = (int)MathF.Round(Position.Y);

        spriteBatch.Draw(pixel, new Rectangle(x, y, Width, Height), new Color(110, 70, 140)); // плащ

        // Лицо видно в зависимости от того, куда смотрим (сзади — только капюшон)
        var skin = new Color(233, 196, 160);
        switch (Facing)
        {
            case Facing.Down:  spriteBatch.Draw(pixel, new Rectangle(x + 2, y + 1, 6, 5), skin); break;
            case Facing.Left:  spriteBatch.Draw(pixel, new Rectangle(x + 1, y + 1, 4, 5), skin); break;
            case Facing.Right: spriteBatch.Draw(pixel, new Rectangle(x + 5, y + 1, 4, 5), skin); break;
            case Facing.Up:    spriteBatch.Draw(pixel, new Rectangle(x + 2, y + 1, 6, 5), new Color(90, 56, 116)); break;
        }
    }
}

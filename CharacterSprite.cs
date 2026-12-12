using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Анимированный спрайт персонажа из листа Ninja Adventure.
// Лист состоит из клеток 16x16: колонки — направления (вниз, вверх, влево, вправо),
// строки — кадры ходьбы (первая строка — стойка).
public class CharacterSprite
{
    private const int Cell = 16;
    private const float FramesPerSecond = 8f;

    private readonly Texture2D _texture;
    private readonly int _walkFrames;
    private float _animTime;

    public CharacterSprite(Texture2D texture)
    {
        _texture = texture;
        _walkFrames = Math.Max(1, Math.Min(4, texture.Height / Cell));
    }

    public void Update(float dt, bool moving)
    {
        _animTime = moving ? _animTime + dt : 0f;
    }

    // boxPosition — левый верхний угол хитбокса персонажа (10x14);
    // спрайт 16x16 ставим так, чтобы ноги совпали с низом хитбокса.
    public void Draw(SpriteBatch sb, Vector2 boxPosition, Facing facing)
    {
        int frame = _animTime <= 0f ? 0 : (int)(_animTime * FramesPerSecond) % _walkFrames;

        int column = facing switch
        {
            Facing.Down => 0,
            Facing.Up => 1,
            Facing.Left => 2,
            _ => 3,
        };

        var source = new Rectangle(column * Cell, frame * Cell, Cell, Cell);
        var position = new Vector2(MathF.Round(boxPosition.X) - 3, MathF.Round(boxPosition.Y) - 2);
        sb.Draw(_texture, position, source, Color.White);
    }
}

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

public enum QuestState { NotStarted, Waiting, Done }

// Что сказать и что произойдёт, когда диалог закончится.
// OnFinish может вернуть сообщение для игрока.
public record DialogueResult(string[] Lines, Func<string> OnFinish);

public class Npc
{
    public const int Width = 10;
    public const int Height = 14;
    private const float Speed = 18f;       // пикселей в секунду
    private const float LeashRadius = 48f; // дальше 3 тайлов от дома не уходит

    private static readonly Random Rng = new();

    public string Name;
    public Vector2 Position;
    public Vector2 Home;
    public Facing Facing = Facing.Down;
    public bool Talking; // во время разговора стоит на месте

    // Задание
    public QuestState State = QuestState.NotStarted;
    public ItemData WantedPotion;
    public int Reward;
    public string[] IntroLines;
    public string[] ReminderLines;
    public string[] ThanksLines;
    public string[] AfterLines;
    public string QuestTitle;
    public string QuestDescription;

    // Внешний вид
    public CharacterSprite Sprite; // если не задан, рисуем цветной прямоугольник
    public Color Dress = new(150, 70, 60);
    public Color Kerchief = new(210, 200, 170);

    // Поведение: гуляет рядом с домом
    private float _timer = 1f;
    private bool _walking;
    private Vector2 _dir;

    public Vector2 Center => Position + new Vector2(Width / 2f, Height / 2f);
    public Rectangle BodyRect => new((int)MathF.Round(Position.X), (int)MathF.Round(Position.Y), Width, Height);
    public Box FeetBox => FeetBoxAt(Position);

    private static Box FeetBoxAt(Vector2 p) => new(p.X + 1, p.Y + Height - 5, p.X + Width - 1, p.Y + Height);

    // Нужно ли показывать над головой восклицательный знак
    public bool HasSomethingToSay(Inventory inventory) =>
        State == QuestState.NotStarted ||
        (State == QuestState.Waiting && inventory.Count(WantedPotion) > 0);

    public void FaceTowards(Vector2 target)
    {
        var d = target - Center;
        if (MathF.Abs(d.X) > MathF.Abs(d.Y))
            Facing = d.X < 0 ? Facing.Left : Facing.Right;
        else
            Facing = d.Y < 0 ? Facing.Up : Facing.Down;
    }

    public DialogueResult StartDialogue(Inventory inventory)
    {
        switch (State)
        {
            case QuestState.NotStarted:
                return new DialogueResult(IntroLines, () =>
                {
                    State = QuestState.Waiting;
                    return $"Задание: {WantedPotion.Name} для {Name}";
                });

            case QuestState.Waiting:
                if (inventory.Count(WantedPotion) > 0)
                {
                    return new DialogueResult(ThanksLines, () =>
                    {
                        inventory.Remove(WantedPotion, 1);
                        inventory.Coins += Reward;
                        State = QuestState.Done;
                        return $"+{Reward} монет";
                    });
                }
                return new DialogueResult(ReminderLines, null);

            default:
                return new DialogueResult(AfterLines, null);
        }
    }

    public void Update(float dt, World world, Player player, IReadOnlyList<Npc> others)
    {
        Sprite?.Update(dt, _walking && !Talking);

        if (Talking) return;

        _timer -= dt;
        if (_timer <= 0f)
        {
            if (_walking)
            {
                _walking = false;
                _timer = 1f + (float)Rng.NextDouble() * 2.5f;
            }
            else
            {
                Facing = (Facing)Rng.Next(4);
                _dir = Facing switch
                {
                    Facing.Up => new Vector2(0, -1),
                    Facing.Down => new Vector2(0, 1),
                    Facing.Left => new Vector2(-1, 0),
                    _ => new Vector2(1, 0),
                };
                _walking = true;
                _timer = 0.4f + (float)Rng.NextDouble() * 0.9f;
            }
        }

        if (!_walking) return;

        var next = Position + _dir * Speed * dt;

        // Не уходим далеко от дома, не лезем в деревья, воду и других
        var box = FeetBoxAt(next);
        bool blocked = Vector2.Distance(next, Home) > LeashRadius
                       || world.BoxCollides(box)
                       || box.Overlaps(player.FeetBox);

        foreach (var other in others)
            if (other != this && box.Overlaps(other.FeetBox))
                blocked = true;

        if (blocked)
        {
            _walking = false;
            _timer = 0.5f;
            return;
        }

        Position = next;
    }

    public void Draw(SpriteBatch sb, Texture2D pixel, bool showMarker, float time)
    {
        int x = (int)MathF.Round(Position.X);
        int y = (int)MathF.Round(Position.Y);

        if (Sprite != null)
        {
            Sprite.Draw(sb, Position, Facing);
        }
        else
        {
            sb.Draw(pixel, new Rectangle(x, y, Width, Height), Dress);       // платье
            sb.Draw(pixel, new Rectangle(x, y, Width, 4), Kerchief);         // платок
            if (Facing != Facing.Up)
                sb.Draw(pixel, new Rectangle(x + 2, y + 2, 6, 4), new Color(233, 196, 160)); // лицо
        }

        // Восклицательный знак над головой
        if (showMarker)
        {
            int bob = (int)MathF.Round(MathF.Sin(time * 4f) * 1.5f);
            var gold = new Color(255, 220, 80);
            sb.Draw(pixel, new Rectangle(x + 4, y - 9 + bob, 2, 5), gold);
            sb.Draw(pixel, new Rectangle(x + 4, y - 3 + bob, 2, 2), gold);
        }
    }

    // Первая жительница деревни
    public static Npc CreateGanna(Vector2 home) => new()
    {
        Name = "Ганна",
        Position = home,
        Home = home,
        WantedPotion = Items.SleepTea,
        Reward = 30,
        QuestTitle = "Бессонница Ганны",
        QuestDescription = "Ганна третью ночь не спит: в лесу кто-то зовёт её по имени. Она просит отвар от бессонницы.",
        IntroLines = new[]
        {
            "О, ты новый знахарь? Слава богам, хоть кто-то остался в этой глуши.",
            "Третью ночь не сплю. Всё слышу, как в лесу кто-то ходит и зовёт меня по имени.",
            "Свари мне отвар от бессонницы, я заплачу. Ромашка у тебя в огороде расти должна."
        },
        ReminderLines = new[]
        {
            "Ну что, отвар готов? Котёл у твоей хижины, ромашка в огороде. Только поторопись, ночь близко."
        },
        ThanksLines = new[]
        {
            "Вот спасибо! Пахнет-то как... Держи, тут тридцать монет.",
            "И знаешь, что я скажу: это не ветер в лесу. Будь осторожен, когда пойдёшь за травами."
        },
        AfterLines = new[]
        {
            "Впервые за неделю выспалась. Спасибо тебе, знахарь."
        }
    };
}

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Окно диалога внизу экрана
public class DialogueBox
{
    private static readonly Rectangle Panel = new(16, 98, 288, 54);
    private const float TextSize = 8f;
    private const float LineHeight = 11f;

    public bool IsOpen { get; private set; }

    private string _speaker;
    private string[] _lines;
    private int _index;
    private Action _onFinish;

    public void Open(string speaker, string[] lines, Action onFinish)
    {
        _speaker = speaker;
        _lines = lines;
        _index = 0;
        _onFinish = onFinish;
        IsOpen = true;
    }

    // Следующая реплика, а после последней диалог закрывается
    public void Advance()
    {
        _index++;
        if (_index >= _lines.Length)
            Finish();
    }

    // Пропустить всё сразу (результат диалога всё равно применится)
    public void Skip() => Finish();

    private void Finish()
    {
        IsOpen = false;
        var callback = _onFinish;
        _onFinish = null;
        callback?.Invoke();
    }

    public void DrawPixels(SpriteBatch sb, Texture2D pixel)
    {
        if (!IsOpen) return;

        sb.Draw(pixel, Panel, new Color(28, 22, 18, 240));
        Hud.DrawBorder(sb, pixel, Panel, new Color(120, 95, 70));
        sb.Draw(pixel, new Rectangle(Panel.X + 4, Panel.Y + 13, Panel.Width - 8, 1), new Color(90, 70, 50));
    }

    public void DrawText(SpriteBatch sb, UiText text)
    {
        if (!IsOpen) return;

        text.Draw(sb, _speaker, new Vector2(Panel.X + 6, Panel.Y + 2), new Color(240, 210, 120));

        float y = Panel.Y + 16;
        foreach (var line in Wrap(text, _lines[_index], Panel.Width - 12))
        {
            text.Draw(sb, line, new Vector2(Panel.X + 6, y), new Color(240, 230, 200), TextSize);
            y += LineHeight;
        }

        string hint = _index < _lines.Length - 1 ? "Пробел — дальше" : "Пробел — закрыть";
        var size = text.Measure(hint, 6);
        text.Draw(sb, hint, new Vector2(Panel.Right - 5 - size.X, Panel.Bottom - 2 - size.Y),
            new Color(160, 150, 130), 6);
    }

    // Перенос длинной фразы на несколько строк по словам
    public static List<string> Wrap(UiText text, string s, float maxWidth, float size = TextSize)
    {
        var result = new List<string>();
        string line = "";

        foreach (var word in s.Split(' '))
        {
            string test = line.Length == 0 ? word : line + " " + word;
            if (text.Measure(test, size).X > maxWidth && line.Length > 0)
            {
                result.Add(line);
                line = word;
            }
            else
            {
                line = test;
            }
        }

        if (line.Length > 0)
            result.Add(line);

        return result;
    }
}

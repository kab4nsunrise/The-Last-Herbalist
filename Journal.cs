using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Журнал заданий (клавиша J)
public class Journal
{
    private const int PanelX = 50, PanelY = 14, PanelW = 220, PanelH = 118;

    public bool IsOpen { get; private set; }

    public void Open() => IsOpen = true;
    public void Close() => IsOpen = false;

    public void DrawPixels(SpriteBatch sb, Texture2D pixel)
    {
        if (!IsOpen) return;

        var panel = new Rectangle(PanelX, PanelY, PanelW, PanelH);
        sb.Draw(pixel, panel, new Color(28, 22, 18, 235));
        Hud.DrawBorder(sb, pixel, panel, new Color(120, 95, 70));
    }

    public void DrawText(SpriteBatch sb, UiText text, IReadOnlyList<Npc> npcs, Inventory inventory)
    {
        if (!IsOpen) return;

        var gold = new Color(240, 210, 120);
        var normal = new Color(220, 210, 185);
        var done = new Color(130, 130, 120);
        var ready = new Color(170, 220, 140);

        text.DrawCentered(sb, "Журнал заданий", PanelY + 3, gold);

        float y = PanelY + 20;
        bool any = false;

        foreach (var npc in npcs)
        {
            if (npc.State == QuestState.NotStarted) continue;
            any = true;

            bool finished = npc.State == QuestState.Done;
            text.Draw(sb, npc.QuestTitle, new Vector2(PanelX + 8, y), finished ? done : gold);
            y += 11;

            foreach (var line in DialogueBox.Wrap(text, npc.QuestDescription, PanelW - 16, 6))
            {
                text.Draw(sb, line, new Vector2(PanelX + 8, y), finished ? done : normal, 6);
                y += 8;
            }

            string status;
            Color statusColor;
            if (finished)
            {
                status = "Выполнено";
                statusColor = done;
            }
            else if (inventory.Count(npc.WantedPotion) > 0)
            {
                status = $"Можно сдавать: {npc.WantedPotion.Name}";
                statusColor = ready;
            }
            else
            {
                status = $"Нужно: {npc.WantedPotion.Name}";
                statusColor = normal;
            }

            text.Draw(sb, status, new Vector2(PanelX + 8, y + 1), statusColor, 6);
            y += 16;

            if (y > PanelY + PanelH - 14) break; // пока без прокрутки
        }

        if (!any)
        {
            text.DrawCentered(sb, "Заданий пока нет.", PanelY + 44, normal);
            text.DrawCentered(sb, "Поговори с жителями деревни.", PanelY + 56, done, 6);
        }

        text.DrawCentered(sb, "J или Esc — закрыть", PanelY + PanelH - 11, new Color(180, 170, 150), 6);
    }
}

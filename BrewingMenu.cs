using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLastHerbalist;

// Окно котла: список рецептов, выбор и варка
public class BrewingMenu
{
    private const int PanelX = 50, PanelY = 14, PanelW = 220, PanelH = 118;
    private const int RowsY = 32, RowHeight = 22;

    public bool IsOpen { get; private set; }
    private int _selected;

    public void Open() { IsOpen = true; _selected = 0; }
    public void Close() => IsOpen = false;

    public void Move(int delta)
    {
        int n = Recipes.All.Count;
        _selected = (_selected + delta + n) % n;
    }

    public string Brew(Inventory inventory)
    {
        var recipe = Recipes.All[_selected];

        if (!recipe.CanBrew(inventory))
            return "Не хватает трав";
        if (!inventory.HasRoomFor(recipe.Result))
            return "Инвентарь полон";

        foreach (var (item, count) in recipe.Ingredients)
            inventory.Remove(item, count);
        inventory.Add(recipe.Result);

        return $"Сварено: {recipe.Result.Name}";
    }

    public void DrawPixels(SpriteBatch sb, Texture2D pixel)
    {
        if (!IsOpen) return;

        var panel = new Rectangle(PanelX, PanelY, PanelW, PanelH);
        sb.Draw(pixel, panel, new Color(28, 22, 18, 235));
        Hud.DrawBorder(sb, pixel, panel, new Color(120, 95, 70));

        // Подсветка выбранного рецепта
        var row = new Rectangle(PanelX + 4, RowsY + _selected * RowHeight - 2, PanelW - 8, RowHeight - 2);
        sb.Draw(pixel, row, new Color(70, 55, 40, 200));
        Hud.DrawBorder(sb, pixel, row, new Color(240, 210, 120));
    }

    public void DrawText(SpriteBatch sb, UiText text, Inventory inventory)
    {
        if (!IsOpen) return;

        var title = new Color(240, 210, 120);
        var normal = new Color(240, 230, 200);
        var enough = new Color(170, 220, 140);
        var missing = new Color(220, 130, 110);

        text.DrawCentered(sb, "Котёл", PanelY + 3, title);

        for (int i = 0; i < Recipes.All.Count; i++)
        {
            var recipe = Recipes.All[i];
            int y = RowsY + i * RowHeight;

            text.Draw(sb, recipe.Result.Name, new Vector2(PanelX + 8, y), normal);

            // «Ромашка 1/2, Мята 0/1» — сколько есть из нужного
            string parts = string.Join(", ", recipe.Ingredients.Select(
                ing => $"{ing.Item.Name} {inventory.Count(ing.Item)}/{ing.Count}"));
            text.Draw(sb, parts, new Vector2(PanelX + 8, y + 10),
                recipe.CanBrew(inventory) ? enough : missing, 6);
        }

        text.DrawCentered(sb, "W/S — выбор   Пробел — сварить   Esc — закрыть",
            PanelY + PanelH - 11, new Color(180, 170, 150), 6);
    }
}

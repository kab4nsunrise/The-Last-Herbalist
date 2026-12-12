using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TheLastHerbalist;

// То, что попадает в файл сохранения
public class SaveData
{
    public int Version { get; set; } = 1;
    public int Day { get; set; } = 1;
    public int Coins { get; set; }
    public float PlayerX { get; set; }
    public float PlayerY { get; set; }
    public int SelectedSlot { get; set; }
    public List<SlotSave> Slots { get; set; } = new();
    public List<SoilSave> Soil { get; set; } = new();
    public Dictionary<string, int> Quests { get; set; } = new(); // имя жителя -> состояние задания
}

public class SlotSave
{
    public int Index { get; set; }
    public string ItemId { get; set; }
    public int Count { get; set; }
}

public class SoilSave
{
    public int X { get; set; }
    public int Y { get; set; }
    public bool Tilled { get; set; }
    public bool Watered { get; set; }
    public string SeedId { get; set; }   // null, если ничего не посажено
    public int DaysGrown { get; set; }
}

public static class SaveSystem
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    // Обычно это C:\Users\<имя>\AppData\Roaming\TheLastHerbalist\save.json
    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TheLastHerbalist", "save.json");

    public static void Save(SaveData data)
    {
        string path = FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Сначала пишем во временный файл: если что-то пойдёт не так,
        // старое сохранение не испортится
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
        File.Move(temp, path, true);
    }

    public static SaveData Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(FilePath), Options);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Не удалось прочитать сохранение: {e.Message}");
            return null;
        }
    }
}

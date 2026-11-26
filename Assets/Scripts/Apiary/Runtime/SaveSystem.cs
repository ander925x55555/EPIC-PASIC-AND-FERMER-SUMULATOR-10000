using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private const string FileName = "dacha_save.json";

    // Файл сохраняется в AppData (Windows) или в песочницу игры (Android/iOS)
    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave() => File.Exists(SavePath);

    public static void Save(SaveGame game)
    {
        if (game == null) return;
        try
        {
            // true = pretty print (читаемый JSON)
            string json = JsonUtility.ToJson(game, true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[SaveSystem] Игра сохранена: {SavePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Ошибка сохранения: {e.Message}");
        }
    }

    public static SaveGame Load()
    {
        if (!HasSave()) return null;
        try
        {
            string json = File.ReadAllText(SavePath);
            var game = JsonUtility.FromJson<SaveGame>(json);
            Debug.Log($"[SaveSystem] Игра загружена: {SavePath}");
            return game;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Ошибка загрузки: {e.Message}");
            return null;
        }
    }

    public static void DeleteSave()
    {
        if (HasSave()) File.Delete(SavePath);
    }
}
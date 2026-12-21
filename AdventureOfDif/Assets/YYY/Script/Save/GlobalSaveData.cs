using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class GlobalSaveData
{
    public List<string> unlockedCGIds = new List<string>();
}

public static class GlobalSaveManager
{
    internal static string SavePath => Path.Combine(Application.persistentDataPath, "GlobalSave.json");

    public static GlobalSaveData Load()
    {
        GlobalSaveData data = File.Exists(SavePath)
            ? JsonUtility.FromJson<GlobalSaveData>(File.ReadAllText(SavePath))
            : null;
        data ??= new GlobalSaveData();
        data.unlockedCGIds ??= new List<string>();
        return data;
    }

    public static void UnlockCG(string cgId)
    {
        if (string.IsNullOrEmpty(cgId))
            return;

        GlobalSaveData data = Load();
        if (data.unlockedCGIds.Contains(cgId))
            return;

        data.unlockedCGIds.Add(cgId);
        Save(data);
    }

    public static bool IsCGUnlocked(string cgId)
    {
        return !string.IsNullOrEmpty(cgId) && Load().unlockedCGIds.Contains(cgId);
    }

    public static void DeleteGlobalSave()
    {
        File.Delete(SavePath);
    }

    private static void Save(GlobalSaveData data)
    {
        Directory.CreateDirectory(Application.persistentDataPath);
        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
    }
}

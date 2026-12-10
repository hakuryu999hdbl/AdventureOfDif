using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum MovementInputMode
{
    KeyboardUntilGamepadUsed = 0,
    GamepadEnabled = 1,
    KeyboardOnly = 2
}

[Serializable]
public class GlobalSaveData
{
    public MovementInputMode movementInputMode;
    public List<string> unlockedCGIds = new List<string>();
}

public static class GlobalSaveManager
{
    private static string SavePath => Path.Combine(Application.persistentDataPath, "GlobalSave.json");

    public static GlobalSaveData Load()
    {
        GlobalSaveData data = File.Exists(SavePath)
            ? JsonUtility.FromJson<GlobalSaveData>(File.ReadAllText(SavePath))
            : null;
        data ??= new GlobalSaveData();
        data.unlockedCGIds ??= new List<string>();
        return data;
    }

    public static void SetMovementInputMode(MovementInputMode mode)
    {
        GlobalSaveData data = Load();
        data.movementInputMode = mode;
        Save(data);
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

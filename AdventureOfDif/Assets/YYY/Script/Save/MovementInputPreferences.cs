using System;
using System.IO;
using UnityEngine;

public enum MovementInputMode
{
    KeyboardUntilGamepadUsed = 0,
    GamepadEnabled = 1,
    KeyboardOnly = 2
}

internal static class MovementInputPreferences
{
    private const string Key = "MovementInputMode";

    public static MovementInputMode Mode
    {
        get
        {
            int value = PlayerPrefs.GetInt(Key, 0);
            return IsValid(value) ? (MovementInputMode)value : MovementInputMode.KeyboardUntilGamepadUsed;
        }
        set
        {
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    private static bool IsValid(int value) =>
        value >= (int)MovementInputMode.KeyboardUntilGamepadUsed && value <= (int)MovementInputMode.KeyboardOnly;

    [Serializable]
    private class LegacyGlobalSave : GlobalSaveData
    {
        public int movementInputMode = -1;
    }

    // 在首个场景读取输入模式前迁移一次，避免初始化设置后又从旧存档恢复。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    private static void MigrateLegacyMode()
    {
        string path = GlobalSaveManager.SavePath;
        if (!File.Exists(path)) return;

        try
        {
            var legacy = new LegacyGlobalSave();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), legacy);
            if (legacy.movementInputMode == -1) return;

            if (!PlayerPrefs.HasKey(Key) && IsValid(legacy.movementInputMode))
                Mode = (MovementInputMode)legacy.movementInputMode;

            // 先保存偏好，再用仅含 CG 记录的新文件替换旧文件。
            var data = new GlobalSaveData();
            if (legacy.unlockedCGIds != null)
                data.unlockedCGIds = legacy.unlockedCGIds;

            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            File.Replace(tempPath, path, null);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                   ex is ArgumentException || ex is NotSupportedException || ex is PlayerPrefsException)
        {
            Debug.LogWarning("输入模式迁移失败，保留原全局存档。" + ex.Message);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System;
using System.IO;
using System.Linq;

public static class SaveManager
{
    // 直接运行 YYY 时没有选择存档，金币和清敌进度只在本次运行中保留。
    private static SaveData preview;

    public static bool IsEncounterCleared(EncounterAreaId areaId, int encounterNumber)
    {
        string slotName = GameFlowData.CurrentPlayer;
        if (areaId == EncounterAreaId.Unassigned)
            return false;

        SaveData data = LoadGame(slotName);
        return data.ClearedEncounters?.Contains(EncounterKey(areaId, encounterNumber)) == true ||
            data.ClearedEncounterAreas?.Contains(areaId) == true;
    }

    public static void SaveEncounterClear(EncounterAreaId areaId, int encounterNumber)
    {
        string slotName = GameFlowData.CurrentPlayer;
        if (areaId == EncounterAreaId.Unassigned)
            return;

        SaveData data = LoadGame(slotName);
        string key = EncounterKey(areaId, encounterNumber);
        if (data.ClearedEncounters == null)
            data.ClearedEncounters = new List<string>();
        if (data.ClearedEncounters.Contains(key))
            return;

        data.ClearedEncounters.Add(key);
        SaveGame(data);
    }

    private static string EncounterKey(EncounterAreaId areaId, int encounterNumber)
    {
        return $"{(int)areaId}_{encounterNumber}";
    }

    private static string GetPath(string saveName)
    {
        return Application.persistentDataPath + "/" + saveName + ".json";
    }

    public static void SaveGame(SaveData data)
    {
        if (string.IsNullOrEmpty(data.slotName))
        {
            preview = data;
            return;
        }

        data.saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); // 更新时间
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetPath(data.slotName), json);
        //Debug.Log("保存到：" + GetPath(data.slotName));
    }//储存存档

    public static SaveData LoadGame(string saveName)
    {
        if (string.IsNullOrEmpty(saveName))
            return preview ??= new SaveData(null);

        string path = GetPath(saveName);
        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<SaveData>(json);
        }
        else
        {
            Debug.Log("未找到存档：" + saveName);
            return new SaveData(saveName);
        }
    }//读取存档

    public static void DeleteGame(string saveName)
    {
        string path = GetPath(saveName);
        if (File.Exists(path)) File.Delete(path);
    }//删除此存档

    public static bool Exists(string saveName)
    {
        return File.Exists(GetPath(saveName));
    }//确认这个存档是否存在
}

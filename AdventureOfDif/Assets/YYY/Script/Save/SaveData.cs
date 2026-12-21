using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public string slotName = "CurrentPlayer"; //存档名称名字
    public string saveTime;// 存档时间（字符串）
    public string NextAreaId;//当前区域位置(进入该场景时保存)
    public List<EncounterAreaId> ClearedEncounterAreas = new List<EncounterAreaId>(); // 兼容按整区清敌的旧存档
    public List<string> ClearedEncounters = new List<string>();

    public int Money;

    // 仅保存永久装备。消耗品在拾取或购买时立即生效。
    public int Incense;
    public int ButtPlug;
    public int Vibrator;
    public string equipmentLeft;
    public string equipmentRight;

    public int GetItem(string key)
    {
        switch (key)
        {
            case nameof(Incense): return Incense;
            case nameof(ButtPlug): return ButtPlug;
            case nameof(Vibrator): return Vibrator;
            default: return 0;
        }
    }

    public void SetItem(string key, int value)
    {
        switch (key)
        {
            case nameof(Incense): Incense = value; break;
            case nameof(ButtPlug): ButtPlug = value; break;
            case nameof(Vibrator): Vibrator = value; break;
        }
    }

    public void AddItem(string key, int delta)
    {
        int newValue = Mathf.Max(0, GetItem(key) + delta);
        SetItem(key, newValue);
    }

    public SaveData(string name)
    {
        slotName = name;
        saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public SaveData()
    {
        saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

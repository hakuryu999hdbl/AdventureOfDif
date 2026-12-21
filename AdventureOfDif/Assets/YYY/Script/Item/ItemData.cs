using UnityEngine;

// 多语言文本
[System.Serializable]
public struct LocalizedText
{
    [TextArea] public string ja;   // 日
    [TextArea] public string zhCN; // 简中
    [TextArea] public string zhTW; // 繁中
    [TextArea] public string en;   // 英
    [TextArea] public string ko;   // 韩

    public string Get(string locale)
    {
        switch (locale)
        {
            case "ja": return string.IsNullOrEmpty(ja) ? en : ja;
            case "zhCN": return string.IsNullOrEmpty(zhCN) ? en : zhCN;
            case "zhTW": return string.IsNullOrEmpty(zhTW) ? en : zhTW;
            case "ko": return string.IsNullOrEmpty(ko) ? en : ko;
            default: return string.IsNullOrEmpty(en) ? zhCN : en;
        }
    }
}

public enum ItemCategory
{
    Consumable,
    Equipment
}

public enum ItemEffectType
{
    HealInstant,      // 恢复生命值
    HealOverTime,     // 持续回血 amount, duration
    RestorePurity,    // 恢复未堕落值
    ArousalOverTime,  // 持续涨“性值” amount, duration
    BuffMoveSpeed,    // 移速加成 pct, duration
    Cleanse,          // 驱散/清除异常
    RestorePurityOverTime
}

[CreateAssetMenu(fileName = "ItemData", menuName = "Game/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemKey;            // 如 "Pudding"
    public Sprite icon;

    public LocalizedText displayName; // 名称
    public LocalizedText description; // 简介

    public int Price = 0;            //价格

    // 效果
    public ItemCategory category;
    public ItemEffectType effectType;
    public int amount = 0;            // 通用强度
    public float duration = 0f;       // 持续时间(秒)
    [Range(0, 100), Tooltip("按上限恢复的百分比，如 15 表示恢复 15%")]
    public float percent;

    [Header("主动装备")]
    [Min(0)] public float cooldown;
    [Min(0)] public int purityCostPerSecond;

    public bool IsEquipment => category == ItemCategory.Equipment && cooldown > 0;

    public bool IsConsumable => category == ItemCategory.Consumable && percent > 0 &&
        (effectType == ItemEffectType.HealInstant || effectType == ItemEffectType.RestorePurity);
}

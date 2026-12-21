public static class EquipmentText
{
    public static string Local(string locale, string zh, string tw, string en, string ja, string ko)
        => locale switch { "zhCN" => zh, "zhTW" => tw, "ja" => ja, "ko" => ko, _ => en };

    public static string Details(ItemData item, string locale)
    {
        if (locale != "zhCN" && locale != "zhTW") return Effect(item, locale);
        string purity = locale == "zhCN" ? "未堕落值" : "未墮落值";
        string points = locale == "zhCN" ? "点" : "點";
        string recover = locale == "zhCN" ? "恢复" : "恢復";
        string duration = (locale == "zhCN" ? "持续" : "持續") + $"{item.duration:0}秒";
        return item.effectType switch
        {
            ItemEffectType.HealOverTime => $"每秒消耗{item.purityCostPerSecond}{points}{purity}\n{recover}{item.amount}{points}生命，{duration}",
            ItemEffectType.RestorePurityOverTime => $"每秒{recover}{item.amount}{points}{purity}，{duration}",
            _ => $"立即{recover}{item.percent:0}%{purity}"
        };
    }

    public static string Effect(ItemData item, string locale)
    {
        string purity = Local(locale, "未堕落值", "未墮落值", "Purity", "純潔値", "순결도");
        switch (item.effectType)
        {
            case ItemEffectType.HealOverTime:
                return $"HP +{item.amount}/s   {purity} −{item.purityCostPerSecond}/s   × {item.duration:0}s";
            case ItemEffectType.RestorePurityOverTime:
                return $"{purity} +{item.amount}/s   × {item.duration:0}s";
            default:
                return $"{purity} +{item.percent:0}%";
        }
    }
}
